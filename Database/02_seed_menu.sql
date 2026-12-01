/* =====================================================================
   Touch Screen Ordering - starter menu data
   Same menu as Models/Catalog.cs. Run after 01_create_tables.sql.

   Safe to run more than once: rows are inserted or updated (MERGE),
   nothing is duplicated. Orders are never touched.
   Run:  sqlcmd -S localhost -E -C -d touchscreen-app-db-local -i 02_seed_menu.sql
   ===================================================================== */

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- Categories ------------------------------------------------------------
MERGE dbo.Categories AS t
USING (VALUES
    (N'popular',  N'Popular',  1),
    (N'burgers',  N'Burgers',  2),
    (N'bowls',    N'Bowls',    3),
    (N'sides',    N'Sides',    4),
    (N'drinks',   N'Drinks',   5),
    (N'desserts', N'Desserts', 6)
) AS s (CategoryId, Name, SortOrder)
ON t.CategoryId = s.CategoryId
WHEN MATCHED THEN UPDATE SET Name = s.Name, SortOrder = s.SortOrder
WHEN NOT MATCHED THEN INSERT (CategoryId, Name, SortOrder) VALUES (s.CategoryId, s.Name, s.SortOrder);

-- Dishes ----------------------------------------------------------------
MERGE dbo.Dishes AS t
USING (VALUES
    (N'smash',     N'Classic Smash',  N'Double beef, cheddar, pickles, house sauce', 9.50,  N'Best seller', 1,
        N'Two smashed beef patties, melted cheddar, pickles and house sauce on a toasted brioche bun.', N'gluten, dairy', 1),
    (N'chicken',   N'Crispy Chicken', N'Buttermilk chicken, slaw, spicy mayo',        8.90,  N'',            1, NULL, NULL, 2),
    (N'garden',    N'Garden Bowl',    N'Quinoa, roasted veg, avocado, tahini',        10.20, N'Vegetarian',  1, NULL, NULL, 3),
    (N'fries',     N'Loaded Fries',   N'Cheese sauce, jalapeño, crispy onion',        5.40,  N'',            1, NULL, NULL, 4),
    (N'lemonade',  N'Lemonade',       N'Fresh-squeezed, lightly sweet',               3.20,  N'',            0, NULL, NULL, 5),
    (N'brownie',   N'Choc Brownie',   N'Warm, with vanilla ice cream',                4.60,  N'New',         0, NULL, NULL, 6),
    (N'rings',     N'Onion Rings',    N'[Description]',                               4.20,  N'',            0, NULL, NULL, 7),
    (N'icedtea',   N'Iced Tea',       N'[Description]',                               2.90,  N'',            0, NULL, NULL, 8),
    (N'softserve', N'Soft Serve',     N'[Description]',                               2.50,  N'',            0, NULL, NULL, 9)
) AS s (DishId, Name, Description, Price, Tag, HasExtras, LongDescription, Allergens, SortOrder)
ON t.DishId = s.DishId
WHEN MATCHED THEN UPDATE SET
    Name = s.Name, Description = s.Description, Price = s.Price, Tag = s.Tag, HasExtras = s.HasExtras,
    LongDescription = s.LongDescription, Allergens = s.Allergens, SortOrder = s.SortOrder
WHEN NOT MATCHED THEN INSERT (DishId, Name, Description, Price, Tag, HasExtras, LongDescription, Allergens, SortOrder)
    VALUES (s.DishId, s.Name, s.Description, s.Price, s.Tag, s.HasExtras, s.LongDescription, s.Allergens, s.SortOrder);

-- Dish <-> Category -----------------------------------------------------
MERGE dbo.DishCategories AS t
USING (VALUES
    (N'smash',     N'popular', 1), (N'smash',     N'burgers',  1),
    (N'chicken',   N'popular', 2), (N'chicken',   N'burgers',  2),
    (N'garden',    N'popular', 3), (N'garden',    N'bowls',    1),
    (N'fries',     N'popular', 4), (N'fries',     N'sides',    1),
    (N'lemonade',  N'popular', 5), (N'lemonade',  N'drinks',   1),
    (N'brownie',   N'popular', 6), (N'brownie',   N'desserts', 1),
    (N'rings',     N'sides',   2),
    (N'icedtea',   N'drinks',  2),
    (N'softserve', N'desserts',2)
) AS s (DishId, CategoryId, SortOrder)
ON t.DishId = s.DishId AND t.CategoryId = s.CategoryId
WHEN MATCHED THEN UPDATE SET SortOrder = s.SortOrder
WHEN NOT MATCHED THEN INSERT (DishId, CategoryId, SortOrder) VALUES (s.DishId, s.CategoryId, s.SortOrder);

-- Sizes -----------------------------------------------------------------
MERGE dbo.Sizes AS t
USING (VALUES
    (N'regular', N'Regular', 0.00, 1),
    (N'large',   N'Large',   2.00, 2)
) AS s (SizeId, Name, PriceAdd, SortOrder)
ON t.SizeId = s.SizeId
WHEN MATCHED THEN UPDATE SET Name = s.Name, PriceAdd = s.PriceAdd, SortOrder = s.SortOrder
WHEN NOT MATCHED THEN INSERT (SizeId, Name, PriceAdd, SortOrder) VALUES (s.SizeId, s.Name, s.PriceAdd, s.SortOrder);

-- Extras ----------------------------------------------------------------
MERGE dbo.Extras AS t
USING (VALUES
    (N'cheese',  N'Extra cheese', 1.00, 1),
    (N'bacon',   N'Crispy bacon', 1.50, 2),
    (N'avocado', N'Avocado',      1.50, 3),
    (N'onion',   N'No onion',     0.00, 4)
) AS s (ExtraId, Name, Price, SortOrder)
ON t.ExtraId = s.ExtraId
WHEN MATCHED THEN UPDATE SET Name = s.Name, Price = s.Price, SortOrder = s.SortOrder
WHEN NOT MATCHED THEN INSERT (ExtraId, Name, Price, SortOrder) VALUES (s.ExtraId, s.Name, s.Price, s.SortOrder);

-- Upsells ("Complete your meal") ----------------------------------------
MERGE dbo.Upsells AS t
USING (VALUES
    (N'icedtea',   1),
    (N'rings',     2),
    (N'softserve', 3)
) AS s (DishId, SortOrder)
ON t.DishId = s.DishId
WHEN MATCHED THEN UPDATE SET SortOrder = s.SortOrder
WHEN NOT MATCHED THEN INSERT (DishId, SortOrder) VALUES (s.DishId, s.SortOrder);

-- Settings --------------------------------------------------------------
MERGE dbo.Settings AS t
USING (VALUES
    (N'TaxRate',  N'0.10'),
    (N'Currency', N'USD')
) AS s (SettingKey, SettingValue)
ON t.SettingKey = s.SettingKey
WHEN NOT MATCHED THEN INSERT (SettingKey, SettingValue) VALUES (s.SettingKey, s.SettingValue);

COMMIT TRANSACTION;
PRINT 'Menu data seeded.';
GO
