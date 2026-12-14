```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 19.673 ns | 7.5763 ns | 0.4153 ns |  0.63 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.518 ns | 0.1633 ns | 0.0090 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 11.220 ns | 1.6517 ns | 0.0905 ns |  0.36 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 30.988 ns | 1.5904 ns | 0.0872 ns |  1.00 | 0.0033 |      56 B |        1.00 |
