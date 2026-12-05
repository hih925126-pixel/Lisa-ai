export const handler = async (event) => {
  if (event.httpMethod !== "POST") {
    return { statusCode: 405, headers: { Allow: "POST" }, body: "Method not allowed" };
  }
  const secure = process.env.CONTEXT === "production" ? "; Secure" : "";
  return {
    statusCode: 200,
    headers: {
      "Content-Type": "application/json",
      "Cache-Control": "no-store",
      "Set-Cookie": "lisa_session=; HttpOnly; SameSite=Strict; Path=/; Max-Age=0" + secure
    },
    body: JSON.stringify({ authenticated: false })
  };
};
