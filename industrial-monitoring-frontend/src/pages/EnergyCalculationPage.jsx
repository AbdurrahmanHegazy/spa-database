import { useEffect, useState } from "react";
import PageHeader from "../components/ui/PageHeader";
import FilterPanel from "../components/ui/FilterPanel";
import FilterInput from "../components/ui/FilterInput";
import FilterSelect from "../components/ui/FilterSelect";
import StatCard from "../components/ui/StatCard";
import SectionCard from "../components/ui/SectionCard";
import PageStateWrapper from "../components/ui/PageStateWrapper";
import { getEnabledOpcUaTags } from "../services/opcUaDiscoveryService";
import { getEnergyCalculation } from "../services/energyCalculationService";

function EnergyCalculationPage() {
  const [filterMode, setFilterMode] = useState("preset");
  const [enabledTags, setEnabledTags] = useState([]);
  const [isTagsLoading, setIsTagsLoading] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState("");
  const [tagSearch, setTagSearch] = useState("");

  const [filters, setFilters] = useState({
    selectedTag: "",
    timeRange: "today",
    from: "",
    to: "",
  });

  const [appliedFilters, setAppliedFilters] = useState({
    tagId: "",
    timeRange: "today",
  });

  const [calculationResult, setCalculationResult] = useState({
    selectedTag: "",
    timeRange: "",
    from: "",
    to: "",
    samplesCount: 0,
    firstSampleTime: null,
    firstSampleValue: null,
    lastSampleTime: null,
    lastSampleValue: null,
    totalEnergy: 0,
    powerUnit: "W",
    energyUnit: "kWh",
    warning: null,
  });

  function formatDateTimeLocal(date) {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, "0");
    const day = String(date.getDate()).padStart(2, "0");
    const hours = String(date.getHours()).padStart(2, "0");
    const minutes = String(date.getMinutes()).padStart(2, "0");

    return `${year}-${month}-${day}T${hours}:${minutes}`;
  }

  function getPresetDateRange(timeRange) {
    const now = new Date();

    switch (timeRange) {
      case "yesterday": {
        const startOfToday = new Date(now);
        startOfToday.setHours(0, 0, 0, 0);

        const startOfYesterday = new Date(startOfToday);
        startOfYesterday.setDate(startOfYesterday.getDate() - 1);

        return {
          from: formatDateTimeLocal(startOfYesterday),
          to: formatDateTimeLocal(startOfToday),
        };
      }

      case "this-week": {
        const startOfWeek = new Date(now);
        const dayOfWeek = startOfWeek.getDay();
        startOfWeek.setDate(startOfWeek.getDate() - dayOfWeek);
        startOfWeek.setHours(0, 0, 0, 0);

        return {
          from: formatDateTimeLocal(startOfWeek),
          to: formatDateTimeLocal(now),
        };
      }

      case "last-week": {
        const startOfCurrentWeek = new Date(now);
        const dayOfWeek = startOfCurrentWeek.getDay();
        startOfCurrentWeek.setDate(startOfCurrentWeek.getDate() - dayOfWeek);
        startOfCurrentWeek.setHours(0, 0, 0, 0);

        const startOfLastWeek = new Date(startOfCurrentWeek);
        startOfLastWeek.setDate(startOfLastWeek.getDate() - 7);

        return {
          from: formatDateTimeLocal(startOfLastWeek),
          to: formatDateTimeLocal(startOfCurrentWeek),
        };
      }

      case "this-month": {
        const startOfMonth = new Date(now.getFullYear(), now.getMonth(), 1);

        return {
          from: formatDateTimeLocal(startOfMonth),
          to: formatDateTimeLocal(now),
        };
      }

      case "this-year": {
        const startOfYear = new Date(now.getFullYear(), 0, 1);

        return {
          from: formatDateTimeLocal(startOfYear),
          to: formatDateTimeLocal(now),
        };
      }

      case "today":
      default: {
        const startOfToday = new Date(now);
        startOfToday.setHours(0, 0, 0, 0);

        return {
          from: formatDateTimeLocal(startOfToday),
          to: formatDateTimeLocal(now),
        };
      }
    }
  }

  function handleFilterChange(field, value) {
    setFilters((prev) => ({
      ...prev,
      [field]: value,
    }));
  }

  async function loadCalculation(requestFilters = {}) {
    try {
      setIsLoading(true);
      setErrorMessage("");

      const data = await getEnergyCalculation(requestFilters);
      setCalculationResult(data);
    } catch (error) {
      setErrorMessage(error.message || "Failed to calculate energy.");
    } finally {
      setIsLoading(false);
    }
  }

  async function handleCalculate() {
    if (!filters.selectedTag) {
      setErrorMessage("Please select a tag first.");
      return;
    }

    const requestFilters =
      filterMode === "preset"
        ? {
            tagId: filters.selectedTag,
            timeRange: filters.timeRange,
          }
        : {
            tagId: filters.selectedTag,
            from: filters.from,
            to: filters.to,
            timeRange: "custom",
          };

    setAppliedFilters(requestFilters);
    await loadCalculation(requestFilters);
  }

  useEffect(() => {
    const presetRange = getPresetDateRange(filters.timeRange);

    setFilters((prev) => ({
      ...prev,
      from: presetRange.from,
      to: presetRange.to,
    }));
  }, []);

  useEffect(() => {
    if (filterMode !== "preset") {
      return;
    }

    const presetRange = getPresetDateRange(filters.timeRange);

    setFilters((prev) => ({
      ...prev,
      from: presetRange.from,
      to: presetRange.to,
    }));
  }, [filterMode, filters.timeRange]);

  useEffect(() => {
    async function loadEnabledTags() {
      try {
        setIsTagsLoading(true);

        const data = await getEnabledOpcUaTags();
        setEnabledTags(data);

        if (data.length > 0) {
          const defaultTagNodeId = data[0].nodeId;

          setFilters((prev) => ({
            ...prev,
            selectedTag: defaultTagNodeId,
          }));

          const defaultRequestFilters = {
            tagId: defaultTagNodeId,
            timeRange: "today",
          };

          setAppliedFilters(defaultRequestFilters);
          await loadCalculation(defaultRequestFilters);
        } else {
          setIsLoading(false);
        }
      } catch (error) {
        setErrorMessage(error.message || "Failed to load enabled tags.");
        setIsLoading(false);
      } finally {
        setIsTagsLoading(false);
      }
    }

    loadEnabledTags();
  }, []);

  useEffect(() => {
    if (!appliedFilters.tagId) {
      return;
    }

    let isMounted = true;
    let timeoutId;

    async function poll() {
      try {
        const data = await getEnergyCalculation(appliedFilters);

        if (!isMounted) {
          return;
        }

        setCalculationResult(data);
        setErrorMessage("");
      } catch (error) {
        if (!isMounted) {
          return;
        }

        setErrorMessage(error.message || "Failed to auto-refresh energy calculation.");
      } finally {
        if (isMounted) {
          timeoutId = setTimeout(poll, 5000);
        }
      }
    }

    timeoutId = setTimeout(poll, 5000);

    return () => {
      isMounted = false;

      if (timeoutId) {
        clearTimeout(timeoutId);
      }
    };
  }, [appliedFilters]);

  const filteredEnabledTags = enabledTags.filter((tag) => {
    const search = tagSearch.trim().toLowerCase();

    if (!search) {
      return true;
    }

    const sectionName = (tag.sectionName ?? "").toLowerCase();
    const displayName = (tag.displayName ?? "").toLowerCase();
    const nodeId = (tag.nodeId ?? "").toLowerCase();

    return (
      sectionName.includes(search) ||
      displayName.includes(search) ||
      nodeId.includes(search)
    );
  });

  const summaryCards = [
    {
      title: "Calculated Energy",
      value: `${calculationResult.totalEnergy ?? 0} ${calculationResult.energyUnit ?? "kWh"}`,
      subtitle: "Integrated from power readings",
    },
    {
      title: "Samples",
      value: calculationResult.samplesCount ?? 0,
      subtitle: "Numeric points used",
    },
    {
      title: "First Power Value",
      value:
        calculationResult.firstSampleValue !== null &&
        calculationResult.firstSampleValue !== undefined
          ? `${calculationResult.firstSampleValue} ${calculationResult.powerUnit ?? "W"}`
          : "--",
      subtitle: calculationResult.firstSampleTime ?? "No data",
    },
    {
      title: "Last Power Value",
      value:
        calculationResult.lastSampleValue !== null &&
        calculationResult.lastSampleValue !== undefined
          ? `${calculationResult.lastSampleValue} ${calculationResult.powerUnit ?? "W"}`
          : "--",
      subtitle: calculationResult.lastSampleTime ?? "No data",
    },
  ];

  return (
    <PageStateWrapper
      isLoading={isLoading}
      errorMessage={errorMessage}
      isEmpty={enabledTags.length === 0}
      loadingTitle="Calculating energy..."
      loadingMessage="Loading tags and calculating energy from power readings."
      errorTitle="Energy calculation unavailable"
      emptyTitle="No enabled tags available"
      emptyMessage="Enable at least one tag in OPC UA Explorer first."
    >
      <div className="trends-page">
        <PageHeader
          title="Energy Calculation"
          subtitle="Calculate energy from power readings over a selected time range."
        />

        <FilterPanel title="Calculation Filters" badge="Power → Energy">
          <FilterInput
            label="Tag Search"
            value={tagSearch}
            onChange={(e) => setTagSearch(e.target.value)}
            placeholder="Search by section, tag name, or node id"
          />

          <FilterSelect
            label="Filter Mode"
            value={filterMode}
            onChange={(e) => setFilterMode(e.target.value)}
            options={[
              { value: "preset", label: "Preset Range" },
              { value: "custom", label: "Custom Range" },
            ]}
          />

          <FilterSelect
            label="Selected Tag"
            value={filters.selectedTag}
            onChange={(e) => handleFilterChange("selectedTag", e.target.value)}
            disabled={isTagsLoading || enabledTags.length === 0}
            options={[
              {
                value: "",
                label: isTagsLoading
                  ? "Loading enabled tags..."
                  : filteredEnabledTags.length === 0
                    ? "No matching enabled tags"
                    : "Select tag",
              },
              ...filteredEnabledTags.map((tag) => ({
                value: tag.nodeId,
                label: `${tag.sectionName} / ${tag.displayName}`,
              })),
            ]}
          />

          <FilterSelect
            label="Time Range"
            value={filters.timeRange}
            onChange={(e) => handleFilterChange("timeRange", e.target.value)}
            disabled={filterMode !== "preset"}
            options={[
              { value: "today", label: "Today" },
              { value: "yesterday", label: "Yesterday" },
              { value: "this-week", label: "This Week" },
              { value: "last-week", label: "Last Week" },
              { value: "this-month", label: "This Month" },
              { value: "this-year", label: "This Year" },
            ]}
          />

          <FilterInput
            label="From"
            type="datetime-local"
            value={filters.from}
            onChange={(e) => handleFilterChange("from", e.target.value)}
            disabled={filterMode !== "custom"}
          />

          <FilterInput
            label="To"
            type="datetime-local"
            value={filters.to}
            onChange={(e) => handleFilterChange("to", e.target.value)}
            disabled={filterMode !== "custom"}
          />

          <div className="filter-actions">
            <button className="primary-button" onClick={handleCalculate}>
              Calculate Energy
            </button>
          </div>
        </FilterPanel>

        <section className="trends-stats-grid">
          {summaryCards.map((item) => (
            <StatCard
              key={item.title}
              title={item.title}
              value={item.value}
              subtitle={item.subtitle}
              className="trends-stat-card"
            />
          ))}
        </section>

        <section className="trends-main-grid">
          <SectionCard
            title="Calculation Summary"
            badge="Integrated Result"
            className="trends-chart-panel"
          >
            <div className="metadata-list">
              <div className="metadata-row">
                <span>Selected Tag</span>
                <strong>{calculationResult.selectedTag || "--"}</strong>
              </div>

              <div className="metadata-row">
                <span>Time Range</span>
                <strong>{calculationResult.timeRange || "--"}</strong>
              </div>

              <div className="metadata-row">
                <span>From</span>
                <strong>{calculationResult.from || "--"}</strong>
              </div>

              <div className="metadata-row">
                <span>To</span>
                <strong>{calculationResult.to || "--"}</strong>
              </div>

              <div className="metadata-row">
                <span>Total Energy</span>
                <strong>
                  {calculationResult.totalEnergy ?? 0} {calculationResult.energyUnit ?? "kWh"}
                </strong>
              </div>
            </div>
          </SectionCard>

          <SectionCard
            title="Warnings"
            badge="Validation"
            className="trends-samples-panel"
          >
            <div className="sample-values-list">
              {calculationResult.warning ? (
                <div className="panel-placeholder">{calculationResult.warning}</div>
              ) : (
                <div className="panel-placeholder">
                  No warnings. Calculation completed successfully.
                </div>
              )}
            </div>
          </SectionCard>
        </section>
      </div>
    </PageStateWrapper>
  );
}

export default EnergyCalculationPage;