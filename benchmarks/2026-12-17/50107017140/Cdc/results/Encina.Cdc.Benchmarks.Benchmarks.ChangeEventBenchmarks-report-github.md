```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 20.508 ns | 2.9062 ns | 0.1593 ns |  0.57 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.490 ns | 0.1992 ns | 0.0109 ns |  0.10 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 12.214 ns | 3.7342 ns | 0.2047 ns |  0.34 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 36.219 ns | 3.0348 ns | 0.1663 ns |  1.00 | 0.0033 |      56 B |        1.00 |
