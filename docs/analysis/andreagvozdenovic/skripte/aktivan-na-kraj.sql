-- An active run is among the newest rows, so it is written again, after all the others.
create temp table active as select * from exploration."TourExecutions" where "Status" = 'Active' and "TouristId" = '20000000-0000-0000-0000-000000000002';
delete from exploration."TourExecutions" where "Id" in (select "Id" from active);
insert into exploration."TourExecutions" select * from active;
analyze exploration."TourExecutions";
