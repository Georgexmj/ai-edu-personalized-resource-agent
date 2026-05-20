package com.ai.Agent;

import com.ai.ApiTemplate.CozeTemplate;
import com.ai.tools.CozeTool;
import com.ai.tools.HttpTools;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.beans.factory.annotation.Qualifier;
import org.springframework.stereotype.Component;

import java.net.http.HttpClient;
import java.util.ArrayList;
import java.util.List;

@Component
public class SuperDecider {
    private CozeTemplate cozeTemplate;
    private HttpClient httpClient;
    private CozeTool cozeTool;
    private HttpTools httpTools;
    @Autowired
    public SuperDecider(
            HttpClient httpClient,
            CozeTool cozeTool,
            HttpTools httpTools,
            @Qualifier("SuperDecider") CozeTemplate cozeTemplate
    ){
        this.httpClient = httpClient;
        this.cozeTool = cozeTool;
        this.httpTools = httpTools;
        this.cozeTemplate = cozeTemplate;
    }

    public List<Integer> getDecideResult(List<String> inputs){
        List<Integer> decideCode = new ArrayList<>();
        for(String input:inputs){
            cozeTemplate.setParameters(new CozeTemplate.Parameters(input));
            decideCode.add(cozeTool.getOutPut(httpTools.request(cozeTemplate)));
        }
        return decideCode;
    }
}
