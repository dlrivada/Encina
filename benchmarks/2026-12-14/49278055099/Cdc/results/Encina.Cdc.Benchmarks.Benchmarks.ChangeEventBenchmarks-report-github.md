```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.66 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 13.757 ns | 1.3377 ns | 0.0733 ns |  0.52 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.117 ns | 0.2109 ns | 0.0116 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression |  8.559 ns | 1.2829 ns | 0.0703 ns |  0.32 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 26.357 ns | 5.4337 ns | 0.2978 ns |  1.00 | 0.0033 |      56 B |        1.00 |
