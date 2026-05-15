package com.ai.ApiTemplate;

import lombok.AllArgsConstructor;
import lombok.Data;
import lombok.NoArgsConstructor;

import java.util.List;

@Data
@NoArgsConstructor
@AllArgsConstructor
public class DeepseekApiTemplate {
    private String model;
    @Data
    @NoArgsConstructor
    @AllArgsConstructor
    //需要用静态类，jackson无法实例化普通类中的普通类，当遇到List<Messages>的时候，
    // 在外层找不到（定义在类的内层），这会抛出错误
    // Thinking同理
    public static class Messages{
        private String role;
        private String content;
    }
    @Data
    @NoArgsConstructor
    @AllArgsConstructor
    public static class Thinking{
        private String type;
    }
    private List<Messages> messages;
    private Thinking thinking;
    private String reasoning_effort;
    private boolean stream;
}
