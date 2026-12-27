-- Purchases per day for 30 days: the function over the column (as now) and a range, without and with an index.
create or replace function pg_temp.ms(query text) returns numeric language plpgsql as $$ declare j json; best numeric; begin
 for i in 1..5 loop execute 'explain (analyze, format json) '||query into j; best := least(best, (j->0->>'Execution Time')::numeric); end loop; return round(best,1); end $$;
\set f 'select ("PurchasedAt" at time zone \'UTC\')::date, count(*) from payment."TourPurchaseTokens" where '
\set fun '("PurchasedAt" at time zone \'UTC\')::date >= current_date - 29 group by 1'
\set ran '"PurchasedAt" >= current_date - 29 group by 1'
select 'bez indeksa: funkcija', pg_temp.ms(:'f' || :'fun'), 'opseg', pg_temp.ms(:'f' || :'ran');
create index proba_datum on payment."TourPurchaseTokens" ("PurchasedAt"); analyze payment."TourPurchaseTokens";
select 'sa indeksom: funkcija', pg_temp.ms(:'f' || :'fun'), 'opseg', pg_temp.ms(:'f' || :'ran');
select '365 dana: opseg sa indeksom', pg_temp.ms(:'f' || '"PurchasedAt" >= current_date - 364 group by 1');
drop index payment.proba_datum;
