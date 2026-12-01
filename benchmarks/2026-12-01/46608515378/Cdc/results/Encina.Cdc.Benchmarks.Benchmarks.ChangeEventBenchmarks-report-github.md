```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.05 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 22.830 ns | 9.9630 ns | 0.5461 ns |  0.62 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.797 ns | 0.1452 ns | 0.0080 ns |  0.10 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 12.479 ns | 1.3415 ns | 0.0735 ns |  0.34 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 36.661 ns | 7.8834 ns | 0.4321 ns |  1.00 | 0.0033 |      56 B |        1.00 |
