// ========================================
// IMPORT
// ========================================

import
{
  isAuthenticated,
  logout,
  getToken
}
from "../services/AuthService";

// ========================================
// CHECK AUTH
// ========================================

export async function checkAuth()
{
  return isAuthenticated();
}

// ========================================
// EXPORTS
// ========================================

export
{
  isAuthenticated,
  logout,
  getToken
};

// ========================================
// DEFAULT EXPORT
// ========================================

export default checkAuth;