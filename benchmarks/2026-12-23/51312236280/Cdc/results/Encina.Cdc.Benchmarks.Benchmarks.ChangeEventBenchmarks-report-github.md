```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 14.976 ns | 1.9994 ns | 0.1096 ns |  0.54 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.188 ns | 0.2409 ns | 0.0132 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression |  8.733 ns | 7.5776 ns | 0.4154 ns |  0.31 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 27.739 ns | 3.8318 ns | 0.2100 ns |  1.00 | 0.0033 |      56 B |        1.00 |
