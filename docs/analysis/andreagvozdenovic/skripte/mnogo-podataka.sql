-- 5,000 tours, 10,000 buyers, 200,000 purchases and 150,000 runs over the last year.
select setseed(0.42);
insert into exploration."Tours" ("Id","AuthorId","Name","Description","Difficulty","Tags","Status","PublishedAt","TransportTimes","RecommendedGroupSize_From","RecommendedGroupSize_To","Length_IsStraightLine","Length_Kilometres")
select md5('tour'||n)::uuid, md5('author'||n%200)::uuid, (array['Tvrđava','Kanjon','Manastir','Jezero','Stari grad'])[1+n%5]||' '||n, repeat('Opis ture kroz zanimljiva mesta. ', 10), 'Easy', array['istorija'], 'Published', now() - random()*interval '700 days', '[{"Minutes": 45, "Transport": "Walking"}]', 1, 10, true, 3
from generate_series(1,5000) n;
insert into exploration."KeyPoints" ("Id","Name","Description","ImageAddress","Location_Latitude","Location_Longitude","VisibleWithoutPurchase","Order","TourId")
select gen_random_uuid(), 'Tačka '||p, repeat('Opis tačke. ', 10), '/api/media/slika.jpg', 44+random(), 20+random(), p=1, p, md5('tour'||n)::uuid from generate_series(1,5000) n, generate_series(1,4) p;
insert into payment."Products" ("Id","TourId","Name","AuthorId","PriceInEc","IsWithdrawn")
select md5('product'||n)::uuid, md5('tour'||n)::uuid, 'Tura '||n, md5('author'||n%200)::uuid, 10+n%40, false from generate_series(1,5000) n;
insert into payment."Wallets" select md5('wallet'||b)::uuid, md5('buyer'||b)::uuid, 100 from generate_series(1,10000) b;
create temp table purchase as
select distinct on (b, t) b, t, now() - random()*interval '365 days' as at from (select 1+n%10000 as b, 1+floor(random()*5000)::int as t from generate_series(1,200000) n) x;
insert into payment."TourPurchaseTokens" ("Id","BuyerId","TourId","PurchasedAt","DiscountInEc")
select gen_random_uuid(), md5('buyer'||b)::uuid, md5('tour'||t)::uuid, at, 0 from purchase order by at;
insert into payment."WalletTransactions" ("Id","Amount","OccurredAt","Kind","WalletId","TourId","DiscountInEc","GiftCardInEc")
select gen_random_uuid(), -(10+t%40), at, 'Purchase', md5('wallet'||b)::uuid, md5('tour'||t)::uuid, 0, 0 from purchase order by at;
insert into exploration."TourExecutions" ("Id","TouristId","TourId","Status","StartPosition_Latitude","StartPosition_Longitude","StartedAt","EndedAt","LastActivity","Completions")
select gen_random_uuid(), md5('buyer'||b)::uuid, md5('tour'||t)::uuid, case when random()<0.6 then 'Completed' else 'Abandoned' end, 45, 20, at, at+interval '2 hours', at+interval '2 hours', '[]'
from purchase where random()<0.75 order by at;
