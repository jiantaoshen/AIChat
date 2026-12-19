// This component lays out the conversation archive, avatar chat, and current conversation log.
import { AvatarStage } from "@/components/AvatarStage";
import { ChatComposer } from "@/components/ChatComposer";
import { ChatLogSidebar } from "@/components/ChatLogSidebar";
import { ConversationSidebar } from "@/components/ConversationSidebar";
import { useChatSession } from "@/hooks/useChatSession";

export function ChatPanel() {
  const chat = useChatSession();

  return (
    <main className="min-h-screen bg-muted p-4 text-foreground">
      <div className="mx-auto grid max-w-[1600px] grid-cols-1 gap-4 xl:h-[calc(100dvh-2rem)] xl:min-h-[32rem] xl:grid-cols-[18rem_minmax(0,1fr)_18rem] 2xl:grid-cols-[20rem_minmax(0,1fr)_20rem]">
        <ConversationSidebar
          activeConversationId={chat.conversationId}
          archiveRevision={chat.archiveRevision}
          isConversationLoading={chat.isConversationLoading}
          voiceEnabled={chat.voiceEnabled}
          onSelectConversation={(conversationId) =>
            void chat.loadConversation(conversationId)
          }
          onNewConversation={chat.resetConversation}
          onToggleVoice={chat.toggleVoice}
        />

        <section className="grid min-h-0 min-w-0 grid-rows-[minmax(0,1fr)_auto] gap-4">
          <AvatarStage
            emotion={chat.decision.emotion}
            emotionIntensity={chat.decision.emotionIntensity}
            gesture={chat.decision.gesture}
            gestureIntensity={chat.decision.gestureIntensity}
            operationalState={chat.operationalState}
            animationKey={chat.animationKey}
            reply={chat.visibleReply}
            canReplay={chat.canReplay}
            onReplay={() => void chat.replayVoice()}
          />

          <ChatComposer
            value={chat.input}
            canSend={chat.canSend}
            isThinking={chat.operationalState === "thinking"}
            isSpeechActive={
              chat.speechState === "synthesizing" ||
              chat.speechState === "speaking"
            }
            onChange={chat.setInput}
            onSend={() => void chat.sendMessage()}
          />
        </section>

        <ChatLogSidebar
          messages={chat.messages}
          isThinking={chat.operationalState === "thinking"}
        />
      </div>
    </main>
  );
}
