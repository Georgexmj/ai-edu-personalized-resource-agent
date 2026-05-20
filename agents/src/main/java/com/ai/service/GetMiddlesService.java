package com.ai.service;

import com.ai.vo.Tasks;
import com.ai.vo.TasksCode;

public interface GetMiddlesService {
    Tasks getTasksLists(String originText) throws Exception;
    TasksCode getTasksCode(String originText) throws Exception;
}
