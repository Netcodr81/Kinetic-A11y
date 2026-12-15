using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Kinetic_A11y.Web.Components.Common.ScreenReaderTranscript;

public partial class ScreenReaderTranscript
{
    private readonly string _instanceId = Guid.NewGuid().ToString("N");
    private ElementReference _playbackButton;
    private ElementReference _transcriptElement;
    private DotNetObjectReference<ScreenReaderTranscript>? _dotNetReference;
    private SpeechInterop? _speechInterop;
    private string? _previousTranscript;
    private string _statusMessage = string.Empty;
    private bool _isSpeaking;
    private bool _transcriptChanged;
    private int _transcriptVersion;

    [Parameter, EditorRequired]
    public string Transcript { get; set; } = string.Empty;

    protected override void OnParametersSet()
    {
        _transcriptChanged = _previousTranscript is not null &&
                             !string.Equals(_previousTranscript, Transcript, StringComparison.Ordinal);
        if (_transcriptChanged)
        {
            _transcriptVersion++;
        }

        _previousTranscript = Transcript;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _dotNetReference = DotNetObjectReference.Create(this);
            _speechInterop = new SpeechInterop(JS, _instanceId);
            await _speechInterop.InitializeAsync(
                _playbackButton,
                _transcriptElement,
                Transcript,
                _dotNetReference);
            return;
        }

        if (_transcriptChanged && _speechInterop is not null)
        {
            await _speechInterop.UpdateTranscriptAsync(_transcriptElement, Transcript);
            _transcriptChanged = false;
        }
    }

    [JSInvokable]
    public Task OnPlaybackStateChanged(bool isSpeaking, string statusMessage)
    {
        return InvokeAsync(() =>
        {
            _isSpeaking = isSpeaking;
            _statusMessage = statusMessage;
            StateHasChanged();
        });
    }

    public async ValueTask DisposeAsync()
    {
        if (_speechInterop is not null)
        {
            await _speechInterop.DisposeAsync();
        }

        _dotNetReference?.Dispose();
    }

    private sealed class SpeechInterop : IAsyncDisposable
    {
        private const string ModulePath =
            "./Components/Common/ScreenReaderTranscript/ScreenReaderTranscript.razor.js";
        private readonly IJSRuntime _js;
        private readonly string _instanceId;
        private IJSObjectReference? _module;

        public SpeechInterop(IJSRuntime js, string instanceId)
        {
            _js = js;
            _instanceId = instanceId;
        }

        public async ValueTask InitializeAsync(
            ElementReference playbackButton,
            ElementReference transcriptElement,
            string transcript,
            DotNetObjectReference<ScreenReaderTranscript> dotNetReference)
        {
            var module = await GetModuleAsync();
            await module.InvokeVoidAsync(
                "initialize",
                playbackButton,
                transcriptElement,
                transcript,
                _instanceId,
                dotNetReference);
        }

        public async ValueTask UpdateTranscriptAsync(ElementReference transcriptElement, string transcript)
        {
            var module = await GetModuleAsync();
            await module.InvokeVoidAsync("updateTranscript", _instanceId, transcriptElement, transcript);
        }

        public async ValueTask DisposeAsync()
        {
            if (_module is null)
            {
                return;
            }

            try
            {
                await _module.InvokeVoidAsync("dispose", _instanceId);
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                _module = null;
                return;
            }

            _module = null;
        }

        private async ValueTask<IJSObjectReference> GetModuleAsync()
        {
            _module ??= await _js.InvokeAsync<IJSObjectReference>("import", ModulePath);
            return _module;
        }
    }
}
