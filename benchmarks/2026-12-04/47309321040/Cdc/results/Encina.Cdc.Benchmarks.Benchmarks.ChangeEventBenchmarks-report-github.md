```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.68 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 24.449 ns | 6.4451 ns | 0.3533 ns |  0.65 | 0.0016 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.947 ns | 0.0625 ns | 0.0034 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 12.709 ns | 0.6164 ns | 0.0338 ns |  0.34 | 0.0007 |      56 B |        1.00 |
| CreateChangeMetadata       | 37.645 ns | 1.7130 ns | 0.0939 ns |  1.00 | 0.0007 |      56 B |        1.00 |
