require('dotenv').config();
const { createApp } = require('./app');
const { initDatabase } = require('./config/db');
const { getEnvConfig } = require('./config/env');

async function start() {
  const { port } = getEnvConfig();
  await initDatabase();
  const app = createApp();
  app.listen(port, () => {
    console.log(`AquaBill Unified Server running at http://localhost:${port}`);
  });
}

start();
