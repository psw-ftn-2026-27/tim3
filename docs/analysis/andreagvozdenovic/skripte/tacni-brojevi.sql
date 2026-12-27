-- The funnel for :d days computed straight from the rows, apart from the application's code.
-- A start before the purchase (a trial) does not count in the time to the start, as in the application.
with p as (select "BuyerId" u, "TourId" t, "PurchasedAt" at from payment."TourPurchaseTokens" where ("PurchasedAt" at time zone 'UTC')::date > (now() at time zone 'UTC')::date - :d),
s as (select "TouristId" u, "TourId" t, min("StartedAt") s from exploration."TourExecutions" group by 1, 2),
c as (select distinct on ("TouristId","TourId") "TouristId" u, "TourId" t, "StartedAt" s, "EndedAt" e from exploration."TourExecutions" where "Status"='Completed' order by 1, 2, "EndedAt")
select :d as dana, count(*) kupljeno, count(s.s) zapoceto, count(c.e) zavrseno, round((avg(extract(epoch from s.s-p.at)/3600) filter (where s.s >= p.at)),4) h_do_pocetka, round(avg(extract(epoch from c.e-c.s)/3600),4) h_do_kraja from p left join s using (u,t) left join c using (u,t);
