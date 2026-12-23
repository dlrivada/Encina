```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 20.797 ns | 3.3862 ns | 0.1856 ns |  0.57 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.488 ns | 0.0400 ns | 0.0022 ns |  0.10 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 12.384 ns | 2.0838 ns | 0.1142 ns |  0.34 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 36.297 ns | 5.0264 ns | 0.2755 ns |  1.00 | 0.0033 |      56 B |        1.00 |
