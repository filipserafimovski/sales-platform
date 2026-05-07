ALTER TABLE operations_Companies
    ADD CustomIndustryName VARCHAR(120) NULL AFTER Industry,
    ADD CustomIndustryKey VARCHAR(120)
        GENERATED ALWAYS AS (COALESCE(CustomIndustryName, '')) STORED;

DROP INDEX UX_Companies_Name_Industry ON operations_Companies;

CREATE UNIQUE INDEX UX_Companies_Name_Industry_Custom
ON operations_Companies (
    Name,
    Industry,
    CustomIndustryKey
);

CREATE INDEX IX_Companies_CustomIndustryName
ON operations_Companies (CustomIndustryName);
