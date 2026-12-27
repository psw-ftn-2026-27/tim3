-- Funnel for :d days, with the index on (TouristId, TourId): the present query and two others.
set statement_timeout = '20s';
select array_agg(distinct "BuyerId") as u, array_agg(distinct "TourId") as t, count(*) as n, array_agg("BuyerId") as pu, array_agg("TourId") as pt from payment."TourPurchaseTokens" where ("PurchasedAt" at time zone 'UTC')::date > (now() at time zone 'UTC')::date - :d \gset
\echo '--' dana :d, kupovina :n
\timing on
\echo sada
select count(*) from (SELECT t."TouristId", t."TourId", min(t."StartedAt"), (SELECT t0."StartedAt" FROM exploration."TourExecutions" t0 WHERE t0."TouristId" = ANY (:'u'::uuid[]) AND t0."TourId" = ANY (:'t'::uuid[]) AND t."TouristId" = t0."TouristId" AND t."TourId" = t0."TourId" AND t0."Status" = 'Completed' ORDER BY t0."EndedAt" LIMIT 1) s, min(t."EndedAt") FILTER (WHERE t."Status" = 'Completed') FROM exploration."TourExecutions" t WHERE t."TouristId" = ANY (:'u'::uuid[]) AND t."TourId" = ANY (:'t'::uuid[]) GROUP BY 1, 2 offset 0) x where s is distinct from now();
\echo jedan prolaz, sve kombinacije (vraca toliko redova)
select count("StartedAt"), count("EndedAt") from exploration."TourExecutions" WHERE "TouristId" = ANY (:'u'::uuid[]) AND "TourId" = ANY (:'t'::uuid[]);
\echo jedan prolaz, samo kupljeni parovi
select count(e."StartedAt"), count(e."EndedAt") from unnest(:'pu'::uuid[], :'pt'::uuid[]) p(u, t) join exploration."TourExecutions" e on e."TouristId" = p.u and e."TourId" = p.t;
