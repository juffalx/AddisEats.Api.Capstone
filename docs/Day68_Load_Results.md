# Day 68 – Load test: 50 concurrent orders (10 users x 5)

Handler simulates a 2 second email provider.

|                                                 | avg        | max        |
| ----------------------------------------------- | ---------- | ---------- |
| BEFORE (request thread waits for the handlers)  | avg 2.473s | max 2.473s |
| AFTER (request only enqueues, the worker sends) | max 2.473s | max 2.461s |

Why: the request used to hold a thread while the email was "sent". Now it writes to an in-memory queue and returns.
The work did not become faster. It left the request. The cost: the queue is in memory, so anything still
queued when the process stops is lost (see the job map).
