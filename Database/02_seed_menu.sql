/* =====================================================================
   Touch Screen Ordering - starter menu data
   Same menu as Models/Catalog.cs: English + Mongolian text, prices in
   tugrug (MNT). Run after 01_create_tables.sql.

   Safe to run more than once: rows are inserted or updated (MERGE),
   nothing is duplicated. Orders and dish photos (ImagePath) are never
   touched. It DOES reset the names, descriptions and prices of the
   starter dishes below to the values in this file.

   This file is UTF-8, so tell sqlcmd with -f 65001 (otherwise the
   Mongolian text is stored as garbage):
   Run:  sqlcmd -S localhost -E -C -d touchscreen-app-db-local -f 65001 -i 02_seed_menu.sql
   ===================================================================== */

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- Categories ------------------------------------------------------------
MERGE dbo.Categories AS t
USING (VALUES
    (N'popular',  N'Popular',  N'Эрэлттэй', 1),
    (N'burgers',  N'Burgers',  N'Бургер',   2),
    (N'bowls',    N'Bowls',    N'Боул',     3),
    (N'sides',    N'Sides',    N'Хачир',    4),
    (N'drinks',   N'Drinks',   N'Ундаа',    5),
    (N'desserts', N'Desserts', N'Амттан',   6)
) AS s (CategoryId, Name, NameMn, SortOrder)
ON t.CategoryId = s.CategoryId
WHEN MATCHED THEN UPDATE SET Name = s.Name, NameMn = s.NameMn, SortOrder = s.SortOrder
WHEN NOT MATCHED THEN INSERT (CategoryId, Name, NameMn, SortOrder) VALUES (s.CategoryId, s.Name, s.NameMn, s.SortOrder);

-- Dishes ----------------------------------------------------------------
-- The tag 'Best seller' (English column) is what gives a dish the highlighted tag on the menu.
MERGE dbo.Dishes AS t
USING (VALUES
    (N'smash', N'Classic Smash', N'Double beef, cheddar, pickles, house sauce', 18900, N'Best seller', 1,
        N'Two smashed beef patties, melted cheddar, pickles and house sauce on a toasted brioche bun.', N'gluten, dairy', 1,
        N'Классик Смаш', N'Давхар үхрийн мах, чеддар бяслаг, даршилсан өргөст хэмх, тусгай соус',
        N'Шарсан бриош талханд хоёр үхрийн махан котлет, хайлсан чеддар бяслаг, даршилсан өргөст хэмх, тусгай соустай.',
        N'глютен, сүү', N'Хамгийн эрэлттэй'),
    (N'chicken', N'Crispy Chicken', N'Buttermilk chicken, slaw, spicy mayo', 17900, N'', 1, NULL, NULL, 2,
        N'Шаржигнуур тахиа', N'Тахианы мах, байцааны салат, халуун ногоотой майонез', NULL, NULL, NULL),
    (N'garden', N'Garden Bowl', N'Quinoa, roasted veg, avocado, tahini', 19900, N'Vegetarian', 1, NULL, NULL, 3,
        N'Ногоотой боул', N'Квиноа, шарсан ногоо, авокадо, тахини', NULL, NULL, N'Цагаан хоол'),
    (N'fries', N'Loaded Fries', N'Cheese sauce, jalapeño, crispy onion', 9900, N'', 1, NULL, NULL, 4,
        N'Бяслагтай фри', N'Бяслагны соус, халапеньо, шаржигнуур сонгино', NULL, NULL, NULL),
    (N'lemonade', N'Lemonade', N'Fresh-squeezed, lightly sweet', 6500, N'', 0, NULL, NULL, 5,
        N'Лимонад', N'Шинэхэн шахсан, бага зэрэг чихэрлэг', NULL, NULL, NULL),
    (N'brownie', N'Choc Brownie', N'Warm, with vanilla ice cream', 8900, N'New', 0, NULL, NULL, 6,
        N'Шоколадтай брауни', N'Бүлээн, ванилийн зайрмагтай', NULL, NULL, N'Шинэ'),
    (N'rings', N'Onion Rings', N'[Description]', 7900, N'', 0, NULL, NULL, 7,
        N'Сонгины цагираг', N'[Тайлбар]', NULL, NULL, NULL),
    (N'icedtea', N'Iced Tea', N'[Description]', 5500, N'', 0, NULL, NULL, 8,
        N'Мөстэй цай', N'[Тайлбар]', NULL, NULL, NULL),
    (N'softserve', N'Soft Serve', N'[Description]', 4900, N'', 0, NULL, NULL, 9,
        N'Зөөлөн зайрмаг', N'[Тайлбар]', NULL, NULL, NULL)
) AS s (DishId, Name, Description, Price, Tag, HasExtras, LongDescription, Allergens, SortOrder,
        NameMn, DescriptionMn, LongDescriptionMn, AllergensMn, TagMn)
ON t.DishId = s.DishId
WHEN MATCHED THEN UPDATE SET
    Name = s.Name, Description = s.Description, Price = s.Price, Tag = s.Tag, HasExtras = s.HasExtras,
    LongDescription = s.LongDescription, Allergens = s.Allergens, SortOrder = s.SortOrder,
    NameMn = s.NameMn, DescriptionMn = s.DescriptionMn, LongDescriptionMn = s.LongDescriptionMn,
    AllergensMn = s.AllergensMn, TagMn = s.TagMn
WHEN NOT MATCHED THEN INSERT (DishId, Name, Description, Price, Tag, HasExtras, LongDescription, Allergens, SortOrder,
                              NameMn, DescriptionMn, LongDescriptionMn, AllergensMn, TagMn)
    VALUES (s.DishId, s.Name, s.Description, s.Price, s.Tag, s.HasExtras, s.LongDescription, s.Allergens, s.SortOrder,
            s.NameMn, s.DescriptionMn, s.LongDescriptionMn, s.AllergensMn, s.TagMn);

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
    (N'regular', N'Regular', N'Энгийн', 0,    1),
    (N'large',   N'Large',   N'Том',    3000, 2)
) AS s (SizeId, Name, NameMn, PriceAdd, SortOrder)
ON t.SizeId = s.SizeId
WHEN MATCHED THEN UPDATE SET Name = s.Name, NameMn = s.NameMn, PriceAdd = s.PriceAdd, SortOrder = s.SortOrder
WHEN NOT MATCHED THEN INSERT (SizeId, Name, NameMn, PriceAdd, SortOrder) VALUES (s.SizeId, s.Name, s.NameMn, s.PriceAdd, s.SortOrder);

-- Extras ----------------------------------------------------------------
MERGE dbo.Extras AS t
USING (VALUES
    (N'cheese',  N'Extra cheese', N'Нэмэлт бяслаг',    2000, 1),
    (N'bacon',   N'Crispy bacon', N'Шаржигнуур бекон', 3000, 2),
    (N'avocado', N'Avocado',      N'Авокадо',          3000, 3),
    (N'onion',   N'No onion',     N'Сонгиногүй',       0,    4)
) AS s (ExtraId, Name, NameMn, Price, SortOrder)
ON t.ExtraId = s.ExtraId
WHEN MATCHED THEN UPDATE SET Name = s.Name, NameMn = s.NameMn, Price = s.Price, SortOrder = s.SortOrder
WHEN NOT MATCHED THEN INSERT (ExtraId, Name, NameMn, Price, SortOrder) VALUES (s.ExtraId, s.Name, s.NameMn, s.Price, s.SortOrder);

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
-- TaxRate is only set the first time (so your own rate is kept); Currency is always MNT.
MERGE dbo.Settings AS t
USING (VALUES
    (N'TaxRate',  N'0.10'),
    (N'Currency', N'MNT')
) AS s (SettingKey, SettingValue)
ON t.SettingKey = s.SettingKey
WHEN MATCHED AND s.SettingKey = N'Currency' THEN UPDATE SET SettingValue = s.SettingValue
WHEN NOT MATCHED THEN INSERT (SettingKey, SettingValue) VALUES (s.SettingKey, s.SettingValue);

COMMIT TRANSACTION;
PRINT 'Menu data seeded.';
GO
