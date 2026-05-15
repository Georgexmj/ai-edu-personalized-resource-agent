package com.ai.service.impl;

import com.ai.Agent.SuperManager;
import com.ai.service.GetMiddlesService;
import com.ai.vo.Tasks;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.stereotype.Service;

import java.util.List;

@Service
public class GetMiddlesImpl implements GetMiddlesService {
    private SuperManager supperManager;

    @Autowired
    public GetMiddlesImpl(SuperManager superManager){
        this.supperManager = superManager;
    }
    @Override
    public Tasks getTasksLists(String originText) throws Exception {
        try {
            supperManager.pushMessage(originText,"user");
            List<String> text = supperManager.getResults();
            Tasks tasks = new Tasks();
            tasks.setTasks(text);
            return tasks;
        } catch (Exception e) {
            throw new RuntimeException(e);
        }

    }
}
