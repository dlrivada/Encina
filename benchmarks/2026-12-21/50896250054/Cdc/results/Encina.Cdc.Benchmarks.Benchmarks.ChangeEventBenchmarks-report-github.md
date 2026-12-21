```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 20.992 ns | 8.9692 ns | 0.4916 ns |  0.58 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.496 ns | 0.2247 ns | 0.0123 ns |  0.10 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 12.334 ns | 2.2191 ns | 0.1216 ns |  0.34 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 36.406 ns | 3.7296 ns | 0.2044 ns |  1.00 | 0.0033 |      56 B |        1.00 |
