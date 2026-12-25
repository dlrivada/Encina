```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 18.188 ns | 3.7800 ns | 0.2072 ns |  0.54 | 0.0016 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.922 ns | 0.0942 ns | 0.0052 ns |  0.09 |      - |         - |        0.00 |
| ChangeEvent_WithExpression |  9.519 ns | 0.9539 ns | 0.0523 ns |  0.28 | 0.0007 |      56 B |        1.00 |
| CreateChangeMetadata       | 33.744 ns | 4.4491 ns | 0.2439 ns |  1.00 | 0.0007 |      56 B |        1.00 |
