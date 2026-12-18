FROM nginx:alpine

# The nginx image runs envsubst on /etc/nginx/templates/*.template at startup,
# which injects APPLYN_PROXY into the proxy_pass target.
COPY nginx/default.conf.template /etc/nginx/templates/default.conf.template
COPY public/ /usr/share/nginx/html/

EXPOSE 80
