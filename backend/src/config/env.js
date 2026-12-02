let warnedMissingSecret = false;

/**
 * Environment configuration and validation.
 */
function getEnvConfig() {
  const isProd = process.env.NODE_ENV === 'production';
  const jwtSecret = process.env.JWT_SECRET;

  if (isProd && (!jwtSecret || jwtSecret === 'your_secret_key' || jwtSecret.length < 16)) {
    throw new Error('JWT_SECRET must be configured with at least 16 characters in production');
  }

  if (!jwtSecret && !warnedMissingSecret) {
    warnedMissingSecret = true;
    console.warn('[Config] JWT_SECRET is not set; using ephemeral development secret.');
  }

  return {
    port: Number(process.env.PORT || 5000),
    nodeEnv: process.env.NODE_ENV || 'development',
    jwtSecret: jwtSecret || 'aquabill-dev-secret-change-in-production',
    jwtExpiresIn: process.env.JWT_EXPIRES_IN || '8h',
    db: {
      host: process.env.DB_HOST || 'localhost',
      port: Number(process.env.DB_PORT || 3306),
      user: process.env.DB_USER || 'root',
      password: process.env.DB_PASSWORD || '',
      database: process.env.DB_NAME || 'aqua_bill',
    },
  };
}

module.exports = {
  getEnvConfig,
};
