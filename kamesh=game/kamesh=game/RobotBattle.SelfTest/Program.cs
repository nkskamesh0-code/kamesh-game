using RobotBattle.SelfTest;

// ---------------------------------------------------------------------------
//  RobotBattle self test runner
//  Usage:  dotnet run --project RobotBattle.SelfTest
// ---------------------------------------------------------------------------
Console.WriteLine("RobotBattle self test");
Console.WriteLine("=====================");

CoreLogicTests.RunAll();
ProEditionTests.RunAll();

return Check.Summarize();
