```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.04 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 13.368 ns | 0.9827 ns | 0.0539 ns |  0.48 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.224 ns | 0.6578 ns | 0.0361 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression |  8.444 ns | 1.3205 ns | 0.0724 ns |  0.31 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 27.674 ns | 5.5557 ns | 0.3045 ns |  1.00 | 0.0033 |      56 B |        1.00 |
