package fileClass;

import java.util.List;

public enum MediaType {

    AUDIO("audio",List.of("mp3","wav")),
    TEXT("text",List.of("md","txt")),
    PHOTO("photo",List.of("jpg","png","webp")),
    VIDEO("video",List.of("mp4","avi","mov"));
    String typeName;
    List<String> supportList;
    MediaType(String typeName,List<String> stringList){
        this.typeName = typeName;
        this.supportList = stringList;
    }

    public String getTypeName() {
        return typeName;
    }
    public List<String> getSupportList(){
        return  supportList;
    }
}
