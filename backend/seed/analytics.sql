-- Starting data for the administrator's analytics page: the figures for a period and the one before
-- it, the funnel, and the search of tours. For a local development database only.
--
-- Run it after the migrations and after the first start of the backend, which creates the demo accounts.
--   psql -h localhost -U postgres -d explorer -v ON_ERROR_STOP=1 -f backend/seed/analytics.sql
--
-- Dates are relative to the moment it is run. Running it again first removes what it added before and
-- then adds it with fresh dates; other data is not touched.
--
-- Every ID starts with a7a11000. The buyers are invented and have no account. The quizzes they solved are
-- known only by their ID, so nothing is added to the list of quizzes.

-- The names have letters that psql on Windows would otherwise read wrongly.
set client_encoding to 'UTF8';

begin;

select setseed(0.42);

create or replace function pg_temp.seed_id(kind int, number bigint) returns uuid language sql as
$$ select ('a7a11000-' || lpad(kind::text, 4, '0') || '-0000-0000-' || lpad(number::text, 12, '0'))::uuid $$;

-- Key points, club members and wallet transactions are deleted together with their owners.
delete from social."Clubs" where "Id"::text like 'a7a11000-%';
delete from social."ChronicleEntries" where "Id"::text like 'a7a11000-%';
delete from games."QuizParticipations" where "Id"::text like 'a7a11000-%';
delete from exploration."TourExecutions" where "Id"::text like 'a7a11000-%';
delete from exploration."Tours" where "Id"::text like 'a7a11000-%';
delete from payment."TourPurchaseTokens" where "Id"::text like 'a7a11000-%';
delete from payment."BundlePurchases" where "Id"::text like 'a7a11000-%';
delete from payment."Bundles" where "Id"::text like 'a7a11000-%';
delete from payment."Wallets" where "Id"::text like 'a7a11000-%';
delete from payment."Products" where "Id"::text like 'a7a11000-%';

-- 24 tours of explorer1. Tour 23 is archived. Nobody starts tour 24. completion is the share of the
-- started runs that are completed.
create temp table seed_tour on commit drop as
select number, name, latitude, longitude, 10 + (number * 7) % 31 as price, 0.15 + (number * 5 % 9) * 0.1 as completion
from (values
    (1, 'Petrovaradinska tvrđava', 45.2520, 19.8620), (2, 'Stari grad Novog Sada', 45.2551, 19.8451),
    (3, 'Sremski Karlovci', 45.2029, 19.9337), (4, 'Manastiri Fruške gore', 45.1510, 19.8630),
    (5, 'Dunavski kej', 45.2490, 19.8520), (6, 'Beogradska tvrđava', 44.8231, 20.4506),
    (7, 'Skadarlija', 44.8178, 20.4645), (8, 'Zemunski Gardoš', 44.8487, 20.4105),
    (9, 'Subotička secesija', 46.1005, 19.6651), (10, 'Palićko jezero', 46.1010, 19.7600),
    (11, 'Viminacijum', 44.7367, 21.2260), (12, 'Golubačka tvrđava', 44.6614, 21.6783),
    (13, 'Lepenski Vir', 44.5561, 22.0240), (14, 'Niška tvrđava', 43.3256, 21.8954),
    (15, 'Studenica', 43.4864, 20.5317), (16, 'Uvački kanjon', 43.4170, 19.9500),
    (17, 'Drvengrad i Mokra Gora', 43.7950, 19.5080), (18, 'Taški put Tare', 43.8890, 19.4460),
    (19, 'Kragujevac kroz istoriju', 44.0128, 20.9114), (20, 'Oplenac', 44.2413, 20.6810),
    (21, 'Resavska pećina', 44.0720, 21.6280), (22, 'Đavolja varoš', 42.9910, 21.4070),
    (23, 'Zimska bajka Kopaonika', 43.2860, 20.8110), (24, 'Vršački breg', 45.1240, 21.3230)
) as tours(number, name, latitude, longitude);

insert into exploration."Tours"
    ("Id", "AuthorId", "Name", "Description", "Difficulty", "Tags", "Status", "PublishedAt", "ArchivedAt",
     "TransportTimes", "RecommendedGroupSize_From", "RecommendedGroupSize_To", "Length_IsStraightLine", "Length_Kilometres")
select pg_temp.seed_id(1, number), '20000000-0000-0000-0000-000000000001', name,
    'Šetnja kroz mesto ' || name || '. Obilazimo najzanimljivije tačke, zastajemo na vidikovcima i usput slušamo priče o ljudima koji su tu živeli, gradili i putovali. Tura je primerena svima koji vole da istražuju polako i da na kraju znaju više nego na početku.',
    (array['Easy', 'Moderate', 'Hard'])[1 + number % 3], array['istorija', 'šetnja'],
    case when number = 23 then 'Archived' else 'Published' end,
    now() - interval '200 days', case when number = 23 then now() - interval '2 days' end,
    '[{"Minutes": 45, "Transport": "Walking"}]', 1, 10, true, 0.68
from seed_tour;

insert into exploration."KeyPoints"
    ("Id", "Name", "Description", "ImageAddress", "Location_Latitude", "Location_Longitude", "VisibleWithoutPurchase", "Order", "TourId")
select pg_temp.seed_id(2, number * 10 + point), (array['Polazak', 'Završetak'])[point], name || ', tačka ' || point || '.',
    'data:image/svg+xml;base64,' || encode('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 160 90"><rect width="160" height="90" fill="#7fb8ad"/><path d="M0 90 50 35 85 70 115 45 160 90z" fill="#2f5d57"/></svg>'::bytea, 'base64'),
    latitude + (point - 1) * 0.005, longitude + (point - 1) * 0.005, point = 1, point, pg_temp.seed_id(1, number)
from seed_tour cross join generate_series(1, 2) as point;
-- PostgreSQL breaks base64 into lines, which an image address must not have.
update exploration."KeyPoints" set "ImageAddress" = replace("ImageAddress", E'\n', '') where "Id"::text like 'a7a11000-%';

insert into payment."Products" ("Id", "TourId", "Name", "AuthorId", "PriceInEc", "IsWithdrawn")
select pg_temp.seed_id(3, number), pg_temp.seed_id(1, number), name, '20000000-0000-0000-0000-000000000001', price, false
from seed_tour;

-- Archived, so it is no longer offered, but its purchases stay.
insert into payment."Bundles" ("Id", "AuthorId", "Name", "Description", "PriceInEc", "Status", "ProductIds", "Revision")
select pg_temp.seed_id(4, 1), '20000000-0000-0000-0000-000000000001', 'Novi Sad u dva koraka',
    'Tvrđava i stari grad zajedno, po nižoj ceni.', 25, 2, array[pg_temp.seed_id(3, 1), pg_temp.seed_id(3, 2)], 1;

-- Purchases of the last 180 days, more of them lately. Buyers 1-70 buy single tours, a fifth of them with
-- 5 EC off. Buyers 71-90 buy the bundle, which is two purchases with one payment.
-- The chances are drawn first, for every pair: a condition with random() on a join is not checked per pair.
create temp table seed_purchase on commit drop as
with chances as materialized (
    select buyer, number as tour, random() as chance from generate_series(1, 70) as buyer cross join seed_tour
)
select row_number() over () as number, buyer, tour, purchased_at, discount, bundled
from (
    select buyer, tour, now() - interval '10 minutes' - power(random(), 1.7) * interval '180 days' as purchased_at,
        case when random() < 0.2 then 5 else 0 end as discount, false as bundled
    from chances
    where chance < 0.1 + (tour * 3 % 8) * 0.05
    union all
    select buyer, tour, now() - (buyer - 70) * interval '4 days', 0, true
    from generate_series(71, 90) as buyer cross join generate_series(1, 2) as tour
) as purchases;

insert into payment."TourPurchaseTokens" ("Id", "BuyerId", "TourId", "PurchasedAt", "DiscountInEc")
select pg_temp.seed_id(5, number), pg_temp.seed_id(9, buyer), pg_temp.seed_id(1, tour), purchased_at, discount
from seed_purchase;

insert into payment."BundlePurchases" ("Id", "BuyerId", "BundleId", "PriceInEc", "PurchasedAt")
select pg_temp.seed_id(6, buyer), pg_temp.seed_id(9, buyer), pg_temp.seed_id(4, 1), 25, purchased_at
from seed_purchase where bundled and tour = 1;

-- Every wallet gets one deposit before the first purchase, and 20 EC stay in it.
create temp table seed_payment on commit drop as
select purchase.number, buyer, purchased_at, discount,
    case when bundled then 25 else price - discount end as amount,
    case when not bundled then pg_temp.seed_id(1, tour) end as tour_id,
    case when bundled then pg_temp.seed_id(4, 1) end as bundle_id
from seed_purchase as purchase join seed_tour as tour on tour.number = purchase.tour
where not bundled or tour = 1;

insert into payment."Wallets" ("Id", "UserId", "Balance")
select distinct pg_temp.seed_id(7, buyer), pg_temp.seed_id(9, buyer), 20 from seed_payment;

insert into payment."WalletTransactions" ("Id", "Amount", "OccurredAt", "Kind", "AdministratorId", "WalletId", "DiscountInEc", "GiftCardInEc")
select pg_temp.seed_id(8, 100000 + buyer), sum(amount) + 20, now() - interval '190 days', 'Deposit',
    '10000000-0000-0000-0000-000000000001', pg_temp.seed_id(7, buyer), 0, 0
from seed_payment group by buyer;

insert into payment."WalletTransactions" ("Id", "Amount", "OccurredAt", "Kind", "WalletId", "TourId", "BundleId", "DiscountInEc", "GiftCardInEc")
select pg_temp.seed_id(8, number), -amount, purchased_at, 'Purchase', pg_temp.seed_id(7, buyer), tour_id, bundle_id, discount, 0
from seed_payment;

-- About two thirds of the purchased tours are started: most after the purchase, some before it, on a
-- trial. A started tour is completed as often as its completion says; otherwise it is abandoned or active.
insert into exploration."TourExecutions"
    ("Id", "TouristId", "TourId", "Status", "StartPosition_Latitude", "StartPosition_Longitude", "StartedAt", "EndedAt", "LastActivity", "Completions")
select pg_temp.seed_id(10, number), pg_temp.seed_id(9, buyer), pg_temp.seed_id(1, tour), status, latitude, longitude, started_at,
    case when status <> 'Active' then started_at + duration end,
    case when status <> 'Active' then started_at + duration else started_at end, '[]'
from (
    select purchase.number, buyer, tour, latitude, longitude,
        purchased_at + case when random() < 0.08 then interval '-6 hours' else (1 + random() * 90) * interval '1 hour' end as started_at,
        (1 + random() * 3) * interval '1 hour' as duration,
        case when random() < completion then 'Completed' when random() < 0.7 then 'Abandoned' else 'Active' end as status
    from seed_purchase as purchase join seed_tour on seed_tour.number = purchase.tour
    where purchase.tour <> 24 and random() < 0.68
) as runs
where started_at + duration < now();

with chances as materialized (
    select quiz, buyer, random() as chance from generate_series(1, 6) as quiz cross join generate_series(1, 70) as buyer
)
insert into games."QuizParticipations" ("Id", "QuizId", "ExplorerId", "CurrentPass", "SolvedAt", "ExperienceGained", "PassQuestionIds", "Answers")
select pg_temp.seed_id(11, quiz * 1000 + buyer), pg_temp.seed_id(12, quiz), pg_temp.seed_id(9, buyer), 1,
    now() - interval '10 minutes' - power(random(), 1.5) * interval '180 days', 10, '{}', '[]'
from chances
where chance < 0.5;

-- Four clubs of explorer1. In the last 30 days all of them went on an outing, in the 30 days before only two.
insert into social."Clubs" ("Id", "OwnerId", "Name", "Description", "Images", "JoinRequests", "Invitations")
select pg_temp.seed_id(13, number), '20000000-0000-0000-0000-000000000001', name, 'Klub ljubitelja prirode i dugih šetnji.', '{}', '[]', '[]'
from (values (1, 'Fruškogorski pešaci'), (2, 'Dunavski biciklisti'), (3, 'Planinari Tare'), (4, 'Gradski istraživači')) as clubs(number, name);

insert into social."ClubMembers" ("Id", "UserId", "ClubId", "Role")
select pg_temp.seed_id(14, number), '20000000-0000-0000-0000-000000000001', pg_temp.seed_id(13, number), 'Member'
from generate_series(1, 4) as number;

insert into social."ChronicleEntries"
    ("Id", "ClubId", "AuthorId", "Title", "OutingDate", "Place", "Description", "Images", "ParticipantIds", "Kind")
select pg_temp.seed_id(15, row_number() over ()), pg_temp.seed_id(13, club), '20000000-0000-0000-0000-000000000001', 'Zajednički izlazak',
    (now() at time zone 'UTC')::date - days_ago, 'Fruška gora', 'Lepo vreme, dobro društvo i nekoliko novih vidikovaca.', '{}',
    array['20000000-0000-0000-0000-000000000001'::uuid], 'Outing'
from (values (1, 1), (2, 2), (1, 5), (3, 9), (4, 16), (2, 23), (1, 38), (2, 47), (3, 75), (1, 110), (4, 140)) as outings(club, days_ago);

commit;
