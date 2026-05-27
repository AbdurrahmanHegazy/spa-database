import { apiGet, buildQueryString } from "./apiClient";

export async function getEnergyCalculation(filters = {}) {
  const queryString = buildQueryString(filters);
  return apiGet(`/EnergyCalculation${queryString}`);
}
