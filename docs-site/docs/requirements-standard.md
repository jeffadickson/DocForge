# Writing Software Requirements: Aviation-Grade Standards {#requirements-standard}

Just as aviation operational procedures rely on rigid, unambiguous grammar (ASD-STE100 / DO-178C / ARP4754A), high-assurance software engineering uses **EARS** combined with **ISO/IEC/IEEE 29148** and the **INCOSE Guide to Writing Requirements (GtWR v4)**.

## 1. EARS — Easy Approach to Requirements Syntax {#ears}

Created at **Rolls-Royce Aero Engines** (Mavin et al., 2009) specifically for jet-engine control software certified under **DO-178B/C**, EARS constrains every requirement to one of five unambiguous templates:

| Pattern | Exact Template | When to Use |
| :--- | :--- | :--- |
| **Ubiquitous** | *The `<system>` shall `<system response>`.* | Always-active invariants (e.g., [DF-UI-001](xref:req:item:DF-UI-001)) |
| **Event-Driven** | *When `<trigger>`, the `<system>` shall `<system response>`.* | Discrete commands, messages, interrupts (e.g., [DF-AGT-002](xref:req:item:DF-AGT-002)) |
| **State-Driven** | *While `<in state>`, the `<system>` shall `<system response>`.* | Active modes or enabled flags (e.g., [DF-AGT-001](xref:req:item:DF-AGT-001)) |
| **Unwanted Behavior** | *If `<unwanted condition>`, then the `<system>` shall `<mitigation>`.* | Fault handling, safety & policy gates (e.g., [DF-REQ-002](xref:req:item:DF-REQ-002)) |
| **Optional Feature** | *Where `<feature is included>`, the `<system>` shall `<system response>`.* | Optional modules or configurations (e.g., [DF-API-003](xref:req:item:DF-API-003)) |

*(Complex requirements compose patterns cleanly: `While <state>, when <trigger>, the <system> shall <response>`.)*

## 2. INCOSE GtWR v4 & ISO/IEC/IEEE 29148 Rules {#incose-29148}

Every normative requirement should satisfy the nine ISO 29148 characteristics — **Necessary, Appropriate, Unambiguous, Complete, Singular, Feasible, Verifiable, Correct, Conforming** — enforced through practical rules:

1. **Modal verb discipline**: Use **`shall`** exclusively for binding requirements, **`should`** for guidance, and **`may`** for permissions.
2. **Active voice & named actor**: Write *"DocForge shall reject..."*, never *"Invalid paths should be rejected"*.
3. **One requirement per statement (Singularity)**: Never combine two verifiable behaviors with *"and"* unless they form one atomic obligation.
4. **Zero vague adjectives**: Ban untestable words (*fast, user-friendly, robust, sufficient, approximately*) — replace with measurable bounds (e.g., *"within `--max-tokens`"*).
5. **Paired acceptance criteria**: Every requirement declares how it will be verified (`test`, `analysis`, `inspection`, or `formal` proof) and is traced via **ReqForge** to `T3_WITNESSED` or `T4_PROVEN`.
