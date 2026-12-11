# Stock Movement Transaction Flow

```mermaid 
flowchart LR
    A[POST /api/products/:id/movements] --> B[BEGIN transaction]
    B --> C[SELECT product FOR UPDATE]
    C --> D{Stock >= Out Qty?}
    D -- No --> E[ROLLBACK + 400 Bad Request]
    D -- Yes --> F[UPDATE products.stock_quantity]
    F --> G[INSERT INTO stock_movements]
    G --> H[COMMIT + 201 Created]
```