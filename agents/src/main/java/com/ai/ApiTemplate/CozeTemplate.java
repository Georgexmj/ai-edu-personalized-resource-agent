package com.ai.ApiTemplate;

import lombok.AllArgsConstructor;
import lombok.Data;
import lombok.NoArgsConstructor;

@Data
@NoArgsConstructor
@AllArgsConstructor
public class CozeTemplate {
    private String workflow_id;
    private String token;
    private String url;
    @Data
    @NoArgsConstructor
    @AllArgsConstructor
    public static class Parameters{
        private String input;
    }
    private Parameters parameters;
    public CozeTemplate(String workflow_id,String token,String url){
        this.workflow_id = workflow_id;
        this.token = token;
        this.url = url;
    }
}
