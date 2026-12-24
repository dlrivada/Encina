```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.01GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 20.788 ns | 2.8481 ns | 0.1561 ns |  0.62 | 0.0016 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.951 ns | 0.1394 ns | 0.0076 ns |  0.09 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 11.521 ns | 2.4501 ns | 0.1343 ns |  0.35 | 0.0007 |      56 B |        1.00 |
| CreateChangeMetadata       | 33.383 ns | 6.6507 ns | 0.3645 ns |  1.00 | 0.0007 |      56 B |        1.00 |
