```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 23.162 ns | 0.6795 ns | 0.0372 ns |  0.61 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.238 ns | 0.0607 ns | 0.0033 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 14.817 ns | 1.5295 ns | 0.0838 ns |  0.39 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 38.248 ns | 4.5926 ns | 0.2517 ns |  1.00 | 0.0033 |      56 B |        1.00 |
