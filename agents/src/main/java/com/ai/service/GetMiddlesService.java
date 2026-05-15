package com.ai.service;

import com.ai.vo.Tasks;

public interface GetMiddlesService {
    Tasks getTasksLists(String originText) throws Exception;
}
