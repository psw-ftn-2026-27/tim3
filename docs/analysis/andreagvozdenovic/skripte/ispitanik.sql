-- The user whose requests are measured (explorer2): a position, a purchased tour with an active run
-- and a wallet with enough EC. The same in the small and in the large database.
delete from maps."UserPositions" where "UserId" = '20000000-0000-0000-0000-000000000002';
delete from payment."TourPurchaseTokens" where "BuyerId" = '20000000-0000-0000-0000-000000000002';
delete from payment."Wallets" where "UserId" = '20000000-0000-0000-0000-000000000002';
delete from payment."ShoppingCarts" where "UserId" = '20000000-0000-0000-0000-000000000002';
delete from exploration."TourExecutions" where "TouristId" = '20000000-0000-0000-0000-000000000002';
insert into maps."UserPositions" values (gen_random_uuid(), '20000000-0000-0000-0000-000000000002', 45.0, 20.0, now());
insert into payment."TourPurchaseTokens" ("Id","BuyerId","TourId","PurchasedAt","DiscountInEc")
values (gen_random_uuid(), '20000000-0000-0000-0000-000000000002', 'a7a11000-0001-0000-0000-000000000001', now() - interval '1 day', 0);
insert into exploration."TourExecutions" ("Id","TouristId","TourId","Status","StartPosition_Latitude","StartPosition_Longitude","StartedAt","LastActivity","Completions")
values (gen_random_uuid(), '20000000-0000-0000-0000-000000000002', 'a7a11000-0001-0000-0000-000000000001', 'Active', 45, 20, now(), now(), '[]');
insert into payment."Wallets" values ('b0000000-0000-0000-0000-000000000002', '20000000-0000-0000-0000-000000000002', 10000000);
insert into payment."WalletTransactions" ("Id","Amount","OccurredAt","Kind","AdministratorId","WalletId","DiscountInEc","GiftCardInEc")
values (gen_random_uuid(), 10000000, now() - interval '2 days', 'Deposit', '10000000-0000-0000-0000-000000000001', 'b0000000-0000-0000-0000-000000000002', 0, 0);
