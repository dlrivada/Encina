```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 19.584 ns | 6.7433 ns | 0.3696 ns |  0.66 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.545 ns | 1.0456 ns | 0.0573 ns |  0.09 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 10.509 ns | 1.3984 ns | 0.0767 ns |  0.36 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 29.592 ns | 0.3497 ns | 0.0192 ns |  1.00 | 0.0033 |      56 B |        1.00 |
