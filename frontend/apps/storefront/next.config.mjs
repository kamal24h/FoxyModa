const api = process.env.FOXY_API_ORIGIN || 'http://127.0.0.1:5100';
export default {
  async rewrites() {
    return [{ source: '/api/v1/auth/:path*', destination: `${api}/api/v1/auth/:path*` }];
  }
};
