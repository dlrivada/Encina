```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 22.393 ns | 7.5830 ns | 0.4157 ns |  0.59 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.483 ns | 0.0187 ns | 0.0010 ns |  0.09 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 13.363 ns | 1.5780 ns | 0.0865 ns |  0.35 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 37.980 ns | 2.2684 ns | 0.1243 ns |  1.00 | 0.0033 |      56 B |        1.00 |
