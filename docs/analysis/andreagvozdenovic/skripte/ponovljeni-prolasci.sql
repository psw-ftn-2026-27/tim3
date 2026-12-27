-- Every third pair gets a second run and every sixth a third one, so the first run, the first completed
-- run and the last run differ.
select setseed(0.7);
create temp table first_run as select *, row_number() over (order by "Id") as n from exploration."TourExecutions" where "Status" <> 'Active';
insert into exploration."TourExecutions" ("Id","TouristId","TourId","Status","StartPosition_Latitude","StartPosition_Longitude","StartedAt","EndedAt","LastActivity","Completions")
select gen_random_uuid(), "TouristId", "TourId", case when random() < 0.6 then 'Completed' else 'Abandoned' end, 45, 20, at, at + interval '3 hours', at + interval '3 hours', '[]'
from first_run, generate_series(1, 2) k, lateral (select "StartedAt" + k * interval '2 days' + random() * interval '1 day' as at) x
where (k = 1 and n % 3 = 0) or (k = 2 and n % 6 = 0);
analyze exploration."TourExecutions";
select n as prolazaka, count(*) as parova from (select count(*) n from exploration."TourExecutions" group by "TouristId","TourId") x group by 1 order by 1;
