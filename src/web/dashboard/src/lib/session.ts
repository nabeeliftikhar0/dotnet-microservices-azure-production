const USER_ID_KEY = "demo_user_id";

export function setUserId(userId: string) {
  localStorage.setItem(USER_ID_KEY, userId);
}

export function getUserId(): string | null {
  return localStorage.getItem(USER_ID_KEY);
}

export function clearUserId() {
  localStorage.removeItem(USER_ID_KEY);
}

