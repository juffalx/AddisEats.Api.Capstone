# Day 68 – Addis Eats Job Map

Rule: anything that leaves a customer or restaurant uninformed is DURABLE. Anything nobody would notice can be IN-MEMORY.

| Work                       | Trigger            | Queue (target) | If it is lost               | Implemented today                                                                   |
| -------------------------- | ------------------ | -------------- | --------------------------- | ----------------------------------------------------------------------------------- |
| Order confirmation email   | OrderPlaced        | Durable        | Customer is not told        | In-memory queue (lost on deploy)                                                    |
| Order confirmation SMS     | OrderPlaced        | Durable        | Customer is not told        | Not built                                                                           |
| Restaurant new-order alert | OrderPlaced        | Durable        | The food is not cooked      | Not built                                                                           |
| Live status push           | OrderStatusChanged | None (direct)  | Screen updates late         | Shares the in-memory queue. Harmless: the client refetches after reconnect (Day 66) |
| Complaint classification   | ComplaintRaised    | In-memory      | Routed to the General queue | In-memory queue                                                                     |
| Menu photo thumbnailing    | PhotoUploaded      | In-memory      | Full image is served        | Not built                                                                           |
| Orphaned file sweep        | Hourly             | Scheduled      | Disk grows slightly         | BackgroundService timer                                                             |
| Restaurant daily digest    | 21:00 Addis        | Scheduled      | One digest is missed        | Not built                                                                           |

Known gap: the email is "Durable" in the design but in-memory in the code. A real durable queue (a Jobs table with a status column) needs a database, which this project does not have yet.
