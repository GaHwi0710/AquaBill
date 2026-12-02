const mysql = require('mysql2/promise');

let pool = null;
let dbReady = false;

/**
 * Get or create the MySQL connection pool.
 */
function getPool() {
  if (!pool) {
    pool = mysql.createPool({
      host: process.env.DB_HOST || 'localhost',
      port: Number(process.env.DB_PORT || 3306),
      user: process.env.DB_USER || 'root',
      password: process.env.DB_PASSWORD || '',
      database: process.env.DB_NAME || 'aqua_bill',
      waitForConnections: true,
      connectionLimit: 10,
      queueLimit: 0,
      connectTimeout: 2000,
    });
  }
  return pool;
}

/**
 * Probe MySQL once at startup; if unreachable, fall back to in-memory store.
 */
async function initDatabase() {
  try {
    const conn = await getPool().getConnection();
    await conn.ping();
    conn.release();
    dbReady = true;
    console.log('[DB] Connected to MySQL:', process.env.DB_NAME || 'aqua_bill');
  } catch (err) {
    dbReady = false;
    console.warn('[DB] MySQL unavailable, running with unified in-memory store:', err.message);
  }
  return dbReady;
}

function isDbReady() {
  return dbReady;
}

/**
 * Execute a callback inside a MySQL transaction.
 */
async function withTransaction(callback) {
  const connection = await getPool().getConnection();
  try {
    await connection.beginTransaction();
    const result = await callback(connection);
    await connection.commit();
    return result;
  } catch (err) {
    await connection.rollback();
    throw err;
  } finally {
    connection.release();
  }
}

module.exports = {
  getPool,
  initDatabase,
  isDbReady,
  withTransaction,
};
