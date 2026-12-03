namespace CPDLCServer.AcarsConnections;

// A message that an ACARS connection received: a CPDLC downlink, an ADS-C message or a control message.
// The connection puts all of its messages in one channel, so that they are processed in the order that they arrived.
public abstract record ReceivedAcarsMessage;
