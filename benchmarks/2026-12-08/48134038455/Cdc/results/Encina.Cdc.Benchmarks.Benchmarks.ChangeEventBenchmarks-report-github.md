```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.61 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 30.406 ns | 4.5614 ns | 0.2500 ns |  0.90 | 0.0054 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.275 ns | 0.1120 ns | 0.0061 ns |  0.10 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 14.767 ns | 5.5573 ns | 0.3046 ns |  0.44 | 0.0022 |      56 B |        1.00 |
| CreateChangeMetadata       | 33.889 ns | 1.4030 ns | 0.0769 ns |  1.00 | 0.0022 |      56 B |        1.00 |
