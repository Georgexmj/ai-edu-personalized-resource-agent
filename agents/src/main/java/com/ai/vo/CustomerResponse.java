package com.ai.vo;

import lombok.Data;

@Data
//用于将程序运行的结果转化为json数据
public class CustomerResponse<T> {
    private Integer code;
    private String message;
    private T data;

    public CustomerResponse() {
    }

    public CustomerResponse(Integer code) {
        this.code = code;
    }


    public CustomerResponse(Integer code, T data) {
        this.code = code;
        this.data = data;
    }


    public CustomerResponse(Integer code, String message) {
        this.code = code;
        this.message = message;
    }

    public static CustomerResponse<?> success() {
        return  new CustomerResponse<>(200);
    }

    public static  <T> CustomerResponse<T> success(T data) {
        return  new CustomerResponse<>(200, data);
    }

    public static CustomerResponse<?> fail(Integer code, String message) {
        return  new CustomerResponse<>(code, message);
    }

    public static CustomerResponse<?> fail(String message) {
        return  new CustomerResponse<>(500, message);
    }

}