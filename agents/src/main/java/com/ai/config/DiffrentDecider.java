package com.ai.config;

import com.ai.ApiTemplate.CozeTemplate;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;
import org.springframework.web.bind.annotation.PostMapping;

@Configuration
public class DiffrentDecider {
    @Value("${agent.decider.token}")
    private String token;

    @Value("${agent.decider.url}")
    private String url;
    @Bean
    public CozeTemplate SuperDecider(
            @Value("${agent.decider.superDecider.workflow_id}") String workflow_id
    ) {
        return new CozeTemplate(workflow_id, token, url);
    }
    @Bean
    public CozeTemplate TextDecider(
            @Value("${agent.decider.textDecider.workflow_id}") String workflow_id
    ){
        return new CozeTemplate(workflow_id,token,url);
    }
}
