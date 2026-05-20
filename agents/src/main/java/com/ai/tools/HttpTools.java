package com.ai.tools;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.ObjectMapper;
import org.slf4j.LoggerFactory;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.context.annotation.Configuration;
import org.springframework.stereotype.Component;

import java.io.IOException;
import java.lang.reflect.InvocationTargetException;
import java.lang.reflect.Method;
import java.net.URI;
import java.net.URISyntaxException;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import org.slf4j.Logger;

@Component
public class HttpTools {

    private HttpClient httpClient;
    private static final Logger logger = LoggerFactory.getLogger(HttpTools.class);
    private static final ObjectMapper MAPPER = new ObjectMapper();
    @Autowired
    public HttpTools(HttpClient httpClient){
        this.httpClient = httpClient;
    }


    public HttpResponse<String> request(Object obj) throws RuntimeException  {
        HttpRequest.Builder httpBuilder = HttpRequest.newBuilder();
        httpBuilder.setHeader("Content-Type","application/json");
        HttpRequest.BodyPublishers bodyPublishers;
        String json;
        try {
            json = MAPPER.writeValueAsString(obj);
        } catch (JsonProcessingException e) {
            throw new RuntimeException(e);
        }

        try{
            Method getToken = obj.getClass().getMethod("getToken");
            String token = getToken.invoke(obj).toString();
            httpBuilder.setHeader("Authorization","Bearer " + token);
        }catch (NoSuchMethodException | IllegalAccessException | InvocationTargetException e){
            logger.info("非严格认证请求");
        }

        try {
            Method getURL = obj.getClass().getMethod("getUrl");
            String url = getURL.invoke(obj).toString();
            httpBuilder.uri(new URI(url));
        }catch (NoSuchMethodException | IllegalAccessException | InvocationTargetException e){
            throw new RuntimeException("未设置请求的URL");
        } catch (URISyntaxException e) {
            throw new RuntimeException("URL解析异常");
        }

        HttpRequest request = httpBuilder.POST(HttpRequest.BodyPublishers.ofString(json)).build();
        try {
            return httpClient.send(request,HttpResponse.BodyHandlers.ofString());
        } catch (IOException e) {
            throw new RuntimeException("Http请求发送失败，I / O 异常");
        } catch (InterruptedException e) {
            throw new RuntimeException("Http请求发送失败，因中断引起");
        }

    }
}
