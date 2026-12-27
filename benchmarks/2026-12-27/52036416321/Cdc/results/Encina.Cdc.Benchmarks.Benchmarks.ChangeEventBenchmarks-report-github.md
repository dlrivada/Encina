```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 14.413 ns | 0.1783 ns | 0.2557 ns |  0.53 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.174 ns | 0.0181 ns | 0.0260 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression |  8.622 ns | 0.1032 ns | 0.1479 ns |  0.32 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 27.024 ns | 0.1067 ns | 0.1460 ns |  1.00 | 0.0033 |      56 B |        1.00 |
