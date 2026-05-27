import axios from "axios";
import { apiGet } from "./apiClient";
import { broadcastSystemStatus } from "../utils/systemStatus";

const API_BASE_URL = "https://localhost:7105/api/opcua";

export async function getOpcUaSections() {
  try {
    const response = await axios.get(`${API_BASE_URL}/sections`);
    broadcastSystemStatus(true);
    return response.data;
  } catch (error) {
    broadcastSystemStatus(false);
    throw error;
  }
}

export async function getOpcUaTagsBySectionId(sectionId) {
  try {
    const response = await axios.get(`${API_BASE_URL}/sections/${sectionId}/tags`);
    broadcastSystemStatus(true);
    return response.data;
  } catch (error) {
    broadcastSystemStatus(false);
    throw error;
  }
}

export async function syncDiscoveredSections() {
  try {
    const response = await axios.post(`${API_BASE_URL}/sections/sync`);
    broadcastSystemStatus(true);
    return response.data;
  } catch (error) {
    broadcastSystemStatus(false);
    throw error;
  }
}

export async function syncDiscoveredTagsForSection(sectionId) {
  try {
    const response = await axios.post(`${API_BASE_URL}/sections/${sectionId}/tags/sync`);
    broadcastSystemStatus(true);
    return response.data;
  } catch (error) {
    broadcastSystemStatus(false);
    throw error;
  }
}

export async function updateSectionEnabledState(sectionId, isEnabled) {
  try {
    const response = await axios.put(
      `${API_BASE_URL}/sections/${sectionId}/enabled`,
      { isEnabled }
    );
    broadcastSystemStatus(true);
    return response.data;
  } catch (error) {
    broadcastSystemStatus(false);
    throw error;
  }
}

export async function updateTagEnabledState(tagId, isEnabled) {
  try {
    const response = await axios.put(
      `${API_BASE_URL}/tags/${tagId}/enabled`,
      { isEnabled }
    );
    broadcastSystemStatus(true);
    return response.data;
  } catch (error) {
    broadcastSystemStatus(false);
    throw error;
  }
}

export async function updateTagsEnabledStateBySection(sectionId, isEnabled) {
  try {
    const response = await axios.put(
      `${API_BASE_URL}/sections/${sectionId}/tags/enabled`,
      { isEnabled }
    );
    broadcastSystemStatus(true);
    return response.data;
  } catch (error) {
    broadcastSystemStatus(false);
    throw error;
  }
}

export async function getEnabledOpcUaTags() {
  return apiGet("/opcua/enabled-tags");
}SVGAElement