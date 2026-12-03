```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.74 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 17.365 ns | 2.3685 ns | 0.1298 ns |  0.52 | 0.0016 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.919 ns | 0.0942 ns | 0.0052 ns |  0.09 |      - |         - |        0.00 |
| ChangeEvent_WithExpression |  9.665 ns | 0.3483 ns | 0.0191 ns |  0.29 | 0.0007 |      56 B |        1.00 |
| CreateChangeMetadata       | 33.581 ns | 7.0023 ns | 0.3838 ns |  1.00 | 0.0007 |      56 B |        1.00 |
