BEGIN;

INSERT INTO users (id, display_name, email, created_at_utc) VALUES
    ('019b0000-0000-7000-8000-000000000001', 'Olena Kovalenko', 'olena.kovalenko@example.com', '2026-11-02 09:00:00+00'),
    ('019b0000-0000-7000-8000-000000000002', 'Taras Shevchuk', 'taras.shevchuk@example.com', '2026-11-02 09:05:00+00'),
    ('019b0000-0000-7000-8000-000000000003', 'Iryna Bondar', 'iryna.bondar@example.com', '2026-11-03 10:30:00+00'),
    ('019b0000-0000-7000-8000-000000000004', 'Andrii Melnyk', 'andrii.melnyk@example.com', '2026-11-04 08:15:00+00'),
    ('019b0000-0000-7000-8000-000000000005', 'Sofiia Tkachenko', 'sofiia.tkachenko@example.com', '2026-11-05 12:00:00+00'),
    ('019b0000-0000-7000-8000-000000000006', 'Maksym Lysenko', 'maksym.lysenko@example.com', '2026-11-06 14:45:00+00')
ON CONFLICT DO NOTHING;

INSERT INTO projects (id, name, description) VALUES
    ('019b0000-0000-7000-8000-000000000101', 'Mobile App', 'iOS and Android client for customers.'),
    ('019b0000-0000-7000-8000-000000000102', 'Payments Platform', 'Card payments, refunds and payouts.'),
    ('019b0000-0000-7000-8000-000000000103', 'Internal Tools', NULL)
ON CONFLICT DO NOTHING;

INSERT INTO project_members (project_id, user_id) VALUES
    ('019b0000-0000-7000-8000-000000000101', '019b0000-0000-7000-8000-000000000001'),
    ('019b0000-0000-7000-8000-000000000101', '019b0000-0000-7000-8000-000000000002'),
    ('019b0000-0000-7000-8000-000000000101', '019b0000-0000-7000-8000-000000000003'),
    ('019b0000-0000-7000-8000-000000000102', '019b0000-0000-7000-8000-000000000001'),
    ('019b0000-0000-7000-8000-000000000102', '019b0000-0000-7000-8000-000000000004'),
    ('019b0000-0000-7000-8000-000000000102', '019b0000-0000-7000-8000-000000000005'),
    ('019b0000-0000-7000-8000-000000000103', '019b0000-0000-7000-8000-000000000006')
ON CONFLICT DO NOTHING;

INSERT INTO tasks (id, project_id, title, description, status, assignee_id, deadline) VALUES
    ('019b0000-0000-7000-8000-000000000201', '019b0000-0000-7000-8000-000000000101',
        'Set up push notifications', 'Use FCM on Android and APNs on iOS.', 'Done',
        '019b0000-0000-7000-8000-000000000002', '2026-12-01'),
    ('019b0000-0000-7000-8000-000000000202', '019b0000-0000-7000-8000-000000000101',
        'Redesign onboarding screens', 'Three screens instead of five, with a skip button.', 'InProgress',
        '019b0000-0000-7000-8000-000000000003', '2026-12-18'),
    ('019b0000-0000-7000-8000-000000000203', '019b0000-0000-7000-8000-000000000101',
        'Fix crash on Android 15 camera permission', NULL, 'InProgress',
        '019b0000-0000-7000-8000-000000000002', '2026-12-12'),
    ('019b0000-0000-7000-8000-000000000204', '019b0000-0000-7000-8000-000000000101',
        'Add dark theme', NULL, 'Todo', NULL, NULL),
    ('019b0000-0000-7000-8000-000000000205', '019b0000-0000-7000-8000-000000000101',
        'Prepare App Store screenshots', 'Six screenshots for each supported device size.', 'Todo',
        '019b0000-0000-7000-8000-000000000001', '2027-01-15'),
    ('019b0000-0000-7000-8000-000000000206', '019b0000-0000-7000-8000-000000000102',
        'Integrate 3-D Secure 2', 'Required for EU cards from January.', 'InProgress',
        '019b0000-0000-7000-8000-000000000004', '2026-12-20'),
    ('019b0000-0000-7000-8000-000000000207', '019b0000-0000-7000-8000-000000000102',
        'Partial refunds', 'Allow refunding part of a captured payment.', 'Todo',
        '019b0000-0000-7000-8000-000000000005', '2027-01-31'),
    ('019b0000-0000-7000-8000-000000000208', '019b0000-0000-7000-8000-000000000102',
        'Daily payout reconciliation report', NULL, 'Done',
        '019b0000-0000-7000-8000-000000000001', '2026-11-28'),
    ('019b0000-0000-7000-8000-000000000209', '019b0000-0000-7000-8000-000000000102',
        'Rotate webhook signing secrets', NULL, 'Todo', NULL, '2026-12-31'),
    ('019b0000-0000-7000-8000-000000000210', '019b0000-0000-7000-8000-000000000103',
        'Migrate CI runners to ARM', 'Cheaper and faster for most of our builds.', 'Todo',
        '019b0000-0000-7000-8000-000000000006', NULL),
    ('019b0000-0000-7000-8000-000000000211', '019b0000-0000-7000-8000-000000000103',
        'Clean up stale feature flags', NULL, 'Done', '019b0000-0000-7000-8000-000000000006', '2026-12-05')
ON CONFLICT DO NOTHING;

INSERT INTO comments (id, task_id, author_id, body) VALUES
    ('019b0000-0000-7000-8000-000000000301', '019b0000-0000-7000-8000-000000000201',
        '019b0000-0000-7000-8000-000000000002', 'Released in 2.4.0, delivery rate looks good.'),
    ('019b0000-0000-7000-8000-000000000302', '019b0000-0000-7000-8000-000000000202',
        '019b0000-0000-7000-8000-000000000001', 'Mockups are in Figma, please check the last screen.'),
    ('019b0000-0000-7000-8000-000000000303', '019b0000-0000-7000-8000-000000000202',
        '019b0000-0000-7000-8000-000000000003', 'Updated the copy, waiting for review.'),
    ('019b0000-0000-7000-8000-000000000304', '019b0000-0000-7000-8000-000000000203',
        '019b0000-0000-7000-8000-000000000003', 'Reproduced on a Pixel 8 after denying the permission once.'),
    ('019b0000-0000-7000-8000-000000000305', '019b0000-0000-7000-8000-000000000203',
        '019b0000-0000-7000-8000-000000000002', 'Found it: the result callback runs after the fragment is detached.'),
    ('019b0000-0000-7000-8000-000000000306', '019b0000-0000-7000-8000-000000000206',
        '019b0000-0000-7000-8000-000000000005', 'Sandbox keys from the acquirer are in the shared vault.'),
    ('019b0000-0000-7000-8000-000000000307', '019b0000-0000-7000-8000-000000000206',
        '019b0000-0000-7000-8000-000000000004', 'Frictionless flow works, challenge flow is next.'),
    ('019b0000-0000-7000-8000-000000000308', '019b0000-0000-7000-8000-000000000209',
        '019b0000-0000-7000-8000-000000000001', 'Let''s keep the old secret valid for 24 hours during rotation.')
ON CONFLICT DO NOTHING;

COMMIT;
