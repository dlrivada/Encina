```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                     | Mean      | Error     | StdDev    | Median    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 20.596 ns | 0.2468 ns | 0.3618 ns | 20.568 ns |  0.57 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.815 ns | 0.2221 ns | 0.3255 ns |  4.100 ns |  0.11 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 11.921 ns | 0.1636 ns | 0.2398 ns | 11.797 ns |  0.33 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 35.942 ns | 0.0996 ns | 0.1428 ns | 35.938 ns |  1.00 | 0.0033 |      56 B |        1.00 |
