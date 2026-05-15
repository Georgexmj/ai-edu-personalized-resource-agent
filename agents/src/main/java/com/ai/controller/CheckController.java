package com.ai.controller;

import com.ai.vo.SupportType;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;
import com.ai.vo.CustomerResponse;

@RestController
@RequestMapping("/api/check")
public class CheckController {
    @GetMapping("/support")
    public CustomerResponse getSupport(){
        return CustomerResponse.success(new SupportType());
    }
}
