package com.ai.service.impl;

import com.ai.Agent.SuperDecider;
import com.ai.Agent.SuperManager;
import com.ai.service.GetMiddlesService;
import com.ai.vo.Tasks;
import com.ai.vo.TasksCode;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.stereotype.Service;

import java.util.List;

@Service
public class GetMiddlesImpl implements GetMiddlesService {
    private SuperManager supperManager;
    private SuperDecider superDecider;

    @Autowired
    public GetMiddlesImpl(SuperManager superManager,SuperDecider superDecider){
        this.supperManager = superManager;
        this.superDecider = superDecider;
    }
    @Override
    public Tasks getTasksLists(String originText) throws RuntimeException {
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

    @Override
    public TasksCode getTasksCode(String originText) throws Exception {
        try {
            Tasks tasks = getTasksLists(originText);
            List<String> taskList = tasks.getTasks();
            List<Integer> codeList = superDecider.getDecideResult(taskList);
            return new TasksCode(codeList);
        } catch (Exception e) {
            throw new RuntimeException(e);
        }

    }
}
