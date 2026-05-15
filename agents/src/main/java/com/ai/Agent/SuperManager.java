package com.ai.Agent;

import com.ai.ApiTemplate.DeepseekApiTemplate;
import com.ai.config.HttpRequestConfig;
import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.JsonMappingException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Component;

import java.io.IOException;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.stream.Collectors;

@Component
public class SuperManager extends PublicAgent {
    private DeepseekApiTemplate deepseekApiTemplate;
    private HttpClient httpClient;
    @Autowired
    public SuperManager(
            @Value("${agent.manager.supermanager.name}")String name,
            @Value("${agent.manager.supermanager.token}") String token,
            @Value("${agent.manager.supermanager.url}") String url,
            HttpClient httpClient
    ){
        super(name, token, url);
        this.httpClient = httpClient;
        deepseekApiTemplate = new DeepseekApiTemplate();
        deepseekApiTemplate.setModel(this.getName());
        deepseekApiTemplate.setReasoning_effort("high");
        deepseekApiTemplate.setStream(false);
        DeepseekApiTemplate.Thinking thinking = new DeepseekApiTemplate.Thinking();
        thinking.setType("enabled");
        DeepseekApiTemplate.Messages system = new DeepseekApiTemplate.Messages();
        system.setRole("system");
        system.setContent("你是一个任务规划专家。用户会提出一个复合需求，你需要将需求拆解成多个步骤，每个步骤用一句话描述任务类型。" +
                "可用的任务类型包括：生成代码、生成视频、生成教学文档、" +
                "生成练习题目。要求：只输出步骤列表，每行一个任务，不要输出序号、不要输出任何解释、不要输出多余的空格。");
        deepseekApiTemplate.setThinking(thinking);
        deepseekApiTemplate.setMessages(new ArrayList<>(List.of(system)));

    }
    public void pushMessage(String content,String role){
        List<DeepseekApiTemplate.Messages> messages = deepseekApiTemplate.getMessages();
        DeepseekApiTemplate.Messages userMessage = new DeepseekApiTemplate.Messages();
        userMessage.setRole(role);
        userMessage.setContent(content);
        messages.add(userMessage);
    }

    public List<String> getResults() throws RuntimeException {
        try{
            ObjectMapper objectMapper = new ObjectMapper();
            String json = objectMapper.writeValueAsString(deepseekApiTemplate);
            System.out.println("Request JSON: " + json);
            HttpRequest request = HttpRequest.newBuilder()
                    .uri(URI.create(this.getUrl()))
                    .header("Content-Type","application/json")
                    .header("Authorization","Bearer "+this.getToken())
                    .POST(HttpRequest.BodyPublishers.ofString(json))
                    .build();
            HttpResponse<String> response = httpClient.send(request, HttpResponse.BodyHandlers.ofString());
            if (response.statusCode() != 200) {
                throw new RuntimeException("DeepSeek API error: " + response.statusCode());
            }

            // 解析响应
            JsonNode root = objectMapper.readTree(response.body());
            String content = root.path("choices").get(0).path("message").path("content").asText();
            pushMessage(content,"assistant");
            // 按行拆分任务
            return Arrays.stream(content.split("\\n"))
                    .map(String::trim)
                    .filter(line -> !line.isEmpty())
                    .collect(Collectors.toList());

        } catch (JsonProcessingException ex) {
            throw new RuntimeException(ex);
        } catch (IOException ex) {
            throw new RuntimeException(ex);
        } catch (InterruptedException ex) {
            throw new RuntimeException(ex);
        }
    }

}
