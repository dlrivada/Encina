```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.03 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 21.271 ns | 2.5232 ns | 0.1383 ns |  0.58 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.819 ns | 0.7260 ns | 0.0398 ns |  0.10 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 12.659 ns | 4.3072 ns | 0.2361 ns |  0.34 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 36.798 ns | 4.4685 ns | 0.2449 ns |  1.00 | 0.0033 |      56 B |        1.00 |
