-- Data of the performance test (RNF-007): 5 users, 5,000 products and 50,000 movements. Only for a disposable database.
CREATE EXTENSION pgcrypto;

-- Same hash as HashService: BCrypt with factor 12 over the SHA-384 of the password
INSERT INTO users (username, name, last_name, role, email, password_hash)
SELECT 'perf' || n, 'Perf', n::text, 0, 'perf' || n || '@example.com',
       crypt(encode(digest('Perf-password-1', 'sha384'), 'base64'), gen_salt('bf', 12))
FROM generate_series(1, 5) n;

INSERT INTO products (name, unit_price, stock_quantity, barcode)
SELECT 'Producto ' || n, 10 + n % 90, 100, '750' || lpad(n::text, 10, '0')
FROM generate_series(1, 5000) n;

-- Ten entries of 10 units per product, during January 2026
INSERT INTO stock_movements (product_id, user_id, movement_type, previous_stock, new_stock, reason, created_at)
SELECT p.id, 1, 0, (n - 1) * 10, n * 10, 'Compra', '2026-01-01T12:00:00Z'::timestamptz + (n - 1) * interval '2 days' + p.id * interval '1 second'
FROM products p CROSS JOIN generate_series(1, 10) n;

ANALYZE;
