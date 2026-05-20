package com.ai.controller;

import com.ai.dto.OriginTasks;
import com.ai.service.GetMiddlesService;
import com.ai.vo.CustomerResponse;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
@RequestMapping("/api/middle")
public class MiddleGoods {
    private GetMiddlesService getMiddles;
    @Autowired
    public MiddleGoods(GetMiddlesService getMiddlesService){
        this.getMiddles = getMiddlesService;
        System.out.println("MiddleGoods initialized with service: " + getMiddles);
    }
    @PostMapping("/request/text")
    public CustomerResponse getMiddleTasks(@RequestBody OriginTasks originTasks){
        try {
            return CustomerResponse.success(getMiddles.getTasksLists(originTasks.getText()));

        } catch (Exception e) {
            System.out.println(e.getMessage());
            return CustomerResponse.fail(e.getMessage());
        }
    }
    @PostMapping("/request/code")
    public CustomerResponse getMiddleTasksCode(@RequestBody OriginTasks originTasks){
        try {
            return CustomerResponse.success(getMiddles.getTasksCode(originTasks.getText()));

        } catch (Exception e) {
            System.out.println(e.getMessage());
            return CustomerResponse.fail(e.getMessage());
        }
    }
}
