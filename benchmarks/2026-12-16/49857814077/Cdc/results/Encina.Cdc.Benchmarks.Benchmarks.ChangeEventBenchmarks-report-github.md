```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.16 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 22.145 ns | 9.8440 ns | 0.5396 ns |  0.60 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.484 ns | 0.0607 ns | 0.0033 ns |  0.09 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 13.015 ns | 9.0055 ns | 0.4936 ns |  0.35 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 37.159 ns | 2.0842 ns | 0.1142 ns |  1.00 | 0.0033 |      56 B |        1.00 |
