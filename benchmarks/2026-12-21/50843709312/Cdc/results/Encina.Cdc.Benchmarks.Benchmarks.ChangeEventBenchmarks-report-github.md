```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.31GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 13.235 ns | 3.7450 ns | 0.2053 ns |  0.51 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.071 ns | 0.3730 ns | 0.0204 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression |  7.923 ns | 3.2401 ns | 0.1776 ns |  0.31 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 25.971 ns | 5.4246 ns | 0.2973 ns |  1.00 | 0.0033 |      56 B |        1.00 |
