CREATE TABLE practice_claims (
    id uuid PRIMARY KEY,
    policy_number varchar(10) NOT NULL,
    description varchar(2000) NOT NULL,
    claimed_amount numeric(18, 2) NOT NULL CHECK (claimed_amount > 0),
    status varchar(20) NOT NULL DEFAULT 'Submitted',
    incident_date date NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now ()
);
INSERT INTO practice_claims (
        id,
        policy_number,
        description,
        claimed_amount,
        incident_date
    )
VALUES (
        gen_random_uuid(),
        'POL-100200',
        'Crached windshield after a stone hit',
        480.00,
        '2026-09-14'
    ),
    (
        gen_random_uuid(),
        'POL-300555',
        'Roof tiles blown out during the storm',
        3400.00,
        '2026-10-11'
    ),
    (
        gen_random_uuid(),
        'POL-420017',
        'Laptop stolen from a locked car',
        2100.00,
        '2026-10-01'
    );
-- Read
SELECT policy_number,
    claimed_amount,
    status
FROM practice_claims
WHERE status = 'Submitted'
ORDER BY claimed_amount DESC;
-- Aggregate
SELECT status,
    count(*) AS claims,
    sum(claimed_amount) AS total
FROM practice_claims
GROUP BY status;
-- Change
UPDATE practice_claims
SET status = 'Approved'
WHERE policy_number = 'POL-100200';
-- Delete
DELETE FROM practice_claims
WHERE policy_number = 'POL-420017';
-- Constraint at work (claimed_amount > 0)
INSERT INTO practice_claims(
        id,
        policy_number,
        description,
        claimed_amount,
        incident_date
    )
VALUES (gen_random_uuid(), 'POL-1', 'x', -5, '2026-01-01');

-- the total claimed per policy, largest first
SELECT policy_number, sum(claimed_amount) AS total
FROM practice_claims
GROUP BY policy_number
ORDER BY total DESC;
-- claims with an incident in October 2026
SELECT policy_number, incident_date
FROM practice_claims
WHERE incident_date >= '2026-10-01' AND incident_date < '2026-11-01';
-- the number of claims above 1,000
SELECT count(*) as total
FROM practice_claims
WHERE claimed_amount > 1000;

DROP TABLE practice_claims;