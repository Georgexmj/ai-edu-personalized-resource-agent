package com.ai.vo;

import fileClass.MediaType;
import lombok.AllArgsConstructor;
import lombok.Data;

import java.util.List;

@Data
@AllArgsConstructor
public class SupportType {
    private List<String> videoType;
    private List<String> audioType;
    private List<String> textType;
    private List<String> photoType;
    public SupportType(){
        videoType = MediaType.VIDEO.getSupportList();
        audioType = MediaType.AUDIO.getSupportList();
        textType = MediaType.TEXT.getSupportList();
        photoType = MediaType.PHOTO.getSupportList();
    }


}
