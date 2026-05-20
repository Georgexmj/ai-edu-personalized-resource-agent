package com.ai.tools;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import org.springframework.stereotype.Component;

import java.net.http.HttpResponse;

@Component
public class CozeTool {
    private static ObjectMapper objectMapper = new ObjectMapper();
    public Integer getOutPut(HttpResponse<String> httpResponse){
        JsonNode root = null;
        try {
            root = objectMapper.readTree(httpResponse.body());
        } catch (JsonProcessingException e) {
            throw new RuntimeException("响应解析Coze请求体异常");
        }
        String data = root.path("data").asText();

        try{
            JsonNode jsonNode = objectMapper.readTree(data).path("output");
            if(!jsonNode.isNumber()){
                throw new RuntimeException("响应解析Coze请求体中data字段异常");
            }
            return jsonNode.asInt();
        } catch (JsonProcessingException e) {
            throw new RuntimeException("响应解析Coze请求体中data字段异常");
        }


    }
}
