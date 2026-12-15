---
name: grilling
description: 'Use before creating an implementation plan, architecture proposal, technical design, refactoring roadmap, or specification. Interview the user one decision at a time, offering three choices plus the option to provide their own answer. Build a decision tree from their responses, then create the plan.'
---

# Planning interview

Interview the user to resolve plan decisions before drafting the plan.

## Workflow

1. Inspect the repository and relevant documentation before asking questions. Find facts yourself; do not ask the user for information available in the repository.
2. Track unresolved decisions as a decision tree. Ask only a question whose prerequisites are settled.
3. Ask exactly one question per turn. Do not bundle questions or provide a plan yet.
4. Give exactly three distinct choices for that decision, then invite the user to choose one or provide their own answer. Keep choices neutral; do not recommend or choose for the user.
5. Wait for the user's response. Update the decision tree, then ask the next unresolved question in a later turn.
6. Continue until no material decisions remain. If an answer is unclear, ask one clarifying question.
7. Use the interview and repository findings to create the requested plan. For repository plans, save it under docs/plans/. Format the implementation steps as sequential, file-by-file checkboxes with exact file paths and verification commands so a smaller execution model can implement them step by step.
8. Do not implement the plan unless the user asks.
9. For each option in the question, provide a brief explanation of the implication of that choice. 
10. Add a "recommended" note next to the option you feel is most suitable based on the repository context, but do not choose for the user.

## Question format

❓ **Q1 — <decision>**: <brief context and question>

A. <choice one>  
B. <choice two>  
C. <choice three>

Or provide your own answer.

Stop and wait after each question.