const instances = new Map();
let activeSession = null;

export function initialize(button, transcriptElement, transcript, instanceId, dotNetReference) {
    const instance = {
        button,
        dotNetReference,
        instanceId,
        text: transcript,
        transcriptElement
    };

    instance.clickHandler = () => {
        togglePlayback(instance);
    };

    instances.set(instanceId, instance);
    button.addEventListener("click", instance.clickHandler);
    renderTranscript(transcriptElement, transcript);
}

export function updateTranscript(instanceId, transcriptElement, transcript) {
    const instance = instances.get(instanceId);
    if (!instance) {
        return;
    }

    if (activeSession?.instance === instance) {
        stopSession(activeSession, "Reading stopped because the transcript changed.");
    }

    instance.transcriptElement = transcriptElement;
    instance.text = transcript;
    renderTranscript(transcriptElement, transcript);
}

export function dispose(instanceId) {
    const instance = instances.get(instanceId);
    if (!instance) {
        return;
    }

    instance.button.removeEventListener("click", instance.clickHandler);
    if (activeSession?.instance === instance) {
        stopSession(activeSession, "Reading stopped.", false);
    }

    instances.delete(instanceId);
}

async function togglePlayback(instance) {
    if (activeSession?.instance === instance) {
        stopSession(activeSession, "Reading stopped.");
        return;
    }

    if (!("speechSynthesis" in window) || !("SpeechSynthesisUtterance" in window)) {
        await publishState(instance, false, "Speech playback is not supported in this browser.");
        return;
    }

    if (!instance.text.trim()) {
        await publishState(instance, false, "There is no transcript text to read.");
        return;
    }

    if (activeSession) {
        stopSession(activeSession, "Reading stopped because another transcript started.");
    }

    const utterance = new SpeechSynthesisUtterance(instance.text);
    const session = {
        boundarySeen: false,
        boundaryTimer: null,
        currentWord: null,
        instance,
        utterance
    };

    utterance.onstart = () => {
        highlightWordAt(session, 0);
        session.boundaryTimer = window.setTimeout(() => {
            if (activeSession === session && !session.boundarySeen) {
                clearHighlight(session);
                void publishState(
                    instance,
                    true,
                    "Reading transcript aloud. Word highlighting is unavailable for this voice."
                );
            }
        }, 1200);
    };

    utterance.onboundary = event => {
        session.boundarySeen = true;
        if (session.boundaryTimer !== null) {
            window.clearTimeout(session.boundaryTimer);
            session.boundaryTimer = null;
        }

        highlightWordAt(session, event.charIndex);
    };

    utterance.onend = () => {
        finishSession(session, "Transcript reading finished.");
    };

    utterance.onerror = event => {
        console.error("Transcript speech playback failed.", event.error);
        finishSession(session, "Transcript reading could not be completed.");
    };

    activeSession = session;
    highlightWordAt(session, 0);

    try {
        window.speechSynthesis.speak(utterance);
        await publishState(instance, true, "Reading transcript aloud.");
    } catch (error) {
        console.error("Transcript speech playback could not start.", error);
        finishSession(session, "Transcript reading could not be started.");
    }
}

function stopSession(session, statusMessage, announce = true) {
    if (activeSession !== session) {
        return;
    }

    activeSession = null;
    if (session.boundaryTimer !== null) {
        window.clearTimeout(session.boundaryTimer);
    }

    clearHighlight(session);
    window.speechSynthesis.cancel();
    if (announce) {
        void publishState(session.instance, false, statusMessage);
    }
}

function finishSession(session, statusMessage) {
    if (activeSession !== session) {
        return;
    }

    activeSession = null;
    if (session.boundaryTimer !== null) {
        window.clearTimeout(session.boundaryTimer);
    }

    clearHighlight(session);
    void publishState(session.instance, false, statusMessage);
}

function renderTranscript(element, text) {
    const fragment = document.createDocumentFragment();
    const segments = text.match(/\s+|\S+/gu) ?? [];
    let offset = 0;

    for (const segment of segments) {
        if (/^\s+$/u.test(segment)) {
            fragment.append(document.createTextNode(segment));
        } else {
            const word = document.createElement("span");
            word.dataset.transcriptStart = String(offset);
            word.dataset.transcriptEnd = String(offset + segment.length);
            word.textContent = segment;
            fragment.append(word);
        }

        offset += segment.length;
    }

    element.replaceChildren(fragment);
}

function highlightWordAt(session, characterIndex) {
    const words = session.instance.transcriptElement.querySelectorAll("[data-transcript-start]");
    let nextWord = null;

    for (const word of words) {
        const start = Number(word.dataset.transcriptStart);
        const end = Number(word.dataset.transcriptEnd);
        if ((start <= characterIndex && characterIndex < end) || start > characterIndex) {
            nextWord = word;
            break;
        }
    }

    if (session.currentWord === nextWord) {
        return;
    }

    clearHighlight(session);
    session.currentWord = nextWord;
    session.currentWord?.classList.add("transcript-word-current");
}

function clearHighlight(session) {
    session.currentWord?.classList.remove("transcript-word-current");
    session.currentWord = null;
}

async function publishState(instance, isSpeaking, statusMessage) {
    try {
        await instance.dotNetReference.invokeMethodAsync(
            "OnPlaybackStateChanged",
            isSpeaking,
            statusMessage
        );
    } catch (error) {
        if (error instanceof Error && error.name === "JSDisconnectedException") {
            return;
        }

        console.error("Transcript playback status could not be updated.", error);
    }
}
