import { Link } from "react-router-dom";
import { useEffect, useState } from "react";
import {
  ResponsiveContainer,
  LineChart,
  Line,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
} from "recharts";
import StatCard from "../components/ui/StatCard";
import SectionCard from "../components/ui/SectionCard";
import PageStateWrapper from "../components/ui/PageStateWrapper";
import { getDashboardData } from "../services/dashboardService";
import { getTrendsData } from "../services/trendsService";

function DashboardPage() {
  const [dashboardData, setDashboardData] = useState({
    kpis: [],
    recentAlerts: [],
    topTags: [],
  });

  const [trendSnapshot, setTrendSnapshot] = useState({
    chartPoints: [],
    selectedTagLabel: "",
  });

  const [isLoading, setIsLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState("");

  useEffect(() => {
    async function loadDashboard() {
      try {
        setIsLoading(true);
        setErrorMessage("");

        const data = await getDashboardData();
        setDashboardData(data);

        const savedTagId = localStorage.getItem("dashboardTrendTag");
        const savedTagLabel = localStorage.getItem("dashboardTrendTagLabel");
        const savedTimeRange = localStorage.getItem("dashboardTrendTimeRange") || "last-24h";

        if (savedTagId) {
          const trendData = await getTrendsData({
            tagId: savedTagId,
            timeRange: savedTimeRange,
          });

          setTrendSnapshot({
            chartPoints: trendData.chartPoints ?? [],
            selectedTagLabel: savedTagLabel || savedTagId,
          });
        }
      } catch (error) {
        setErrorMessage(error.message || "Failed to load dashboard data.");
      } finally {
        setIsLoading(false);
      }
    }

    loadDashboard();
  }, []);

  const trendChartData = trendSnapshot.chartPoints.map((point) => {
    const timestamp = point.timestampUtc ? new Date(point.timestampUtc) : null;

    let xLabel = point.time ?? "";

    if (timestamp) {
      xLabel = timestamp.toLocaleTimeString([], {
        hour: "2-digit",
        minute: "2-digit",
      });
    }

    return {
      ...point,
      xLabel,
    };
  });

  return (
    <PageStateWrapper
      isLoading={isLoading}
      errorMessage={errorMessage}
      isEmpty={dashboardData.kpis.length === 0}
      loadingTitle="Loading dashboard..."
      loadingMessage="Fetching KPI and summary data."
      errorTitle="Dashboard unavailable"
      emptyTitle="No dashboard data"
      emptyMessage="There is no summary data available right now."
    >
      <div className="dashboard-page">
        <section className="dashboard-kpis">
          {dashboardData.kpis.map((item) => (
            <StatCard
              key={item.title}
              title={item.title}
              value={item.value}
              subtitle={item.subtitle}
            />
          ))}
        </section>

        <section className="dashboard-status-grid">
          <SectionCard
            title="Recent Alerts"
            badge={`${dashboardData.recentAlerts.length} Active`}
            badgeClassName="warning"
          >
            <div className="alert-list">
              {dashboardData.recentAlerts.length === 0 ? (
                <div className="panel-placeholder">No active alerts.</div>
              ) : (
                dashboardData.recentAlerts.map((alert) => (
                  <div key={`${alert.title}-${alert.source}`} className="alert-row">
                    <strong>{alert.title}</strong>
                    <span>{alert.source}</span>
                  </div>
                ))
              )}
            </div>
          </SectionCard>

          <SectionCard title="Top Tags" badge="Preview" className="dashboard-top-tags-panel">
            <div className="tag-preview-list">
              {dashboardData.topTags.length === 0 ? (
                <div className="panel-placeholder">No enabled live tags available.</div>
              ) : (
                dashboardData.topTags.map((tag) => (
                  <Link
                    key={tag.id}
                    to={`/tags/${tag.id}`}
                    className="tag-preview-row clickable-card"
                  >
                    <span>{tag.name}</span>
                    <strong>{tag.value}</strong>
                  </Link>
                ))
              )}
            </div>
          </SectionCard>
        </section>

        <section className="dashboard-bottom-grid">
          <SectionCard title="Trend Snapshot" badge="Live Preview" className="dashboard-trend-panel">
            {trendSnapshot.selectedTagLabel ? (
              <div
                style={{
                  marginBottom: "12px",
                  color: "#9fb0c3",
                  fontSize: "14px",
                }}
              >
                Last viewed tag: <strong style={{ color: "#e6edf3" }}>{trendSnapshot.selectedTagLabel}</strong>
              </div>
            ) : null}

            {trendChartData.length === 0 ? (
              <div className="panel-placeholder">
                No recent trend snapshot available. Open Trends and search a tag first.
              </div>
            ) : (
              <div className="trend-chart-container">
                <ResponsiveContainer width="100%" height={280}>
                  <LineChart data={trendChartData}>
                    <CartesianGrid stroke="rgba(148, 163, 184, 0.12)" />
                    <XAxis dataKey="xLabel" stroke="#9fb0c3" />
                    <YAxis stroke="#9fb0c3" />
                    <Tooltip
                      contentStyle={{
                        background: "#081121",
                        border: "1px solid rgba(148, 163, 184, 0.15)",
                        borderRadius: "12px",
                        color: "#e6edf3",
                      }}
                    />
                    <Line
                      type="monotone"
                      dataKey="value"
                      stroke="#3b82f6"
                      strokeWidth={3}
                      dot={false}
                      activeDot={{ r: 4 }}
                    />
                  </LineChart>
                </ResponsiveContainer>
              </div>
            )}

            <div style={{ marginTop: "16px" }}>
              <Link
                to="/trends"
                className="primary-button"
                style={{
                  textDecoration: "none",
                  display: "inline-flex",
                  alignItems: "center",
                  justifyContent: "center",
                }}
              >
                Open Trends
              </Link>
            </div>
          </SectionCard>
        </section>
      </div>
    </PageStateWrapper>
  );
}

export default DashboardPage;