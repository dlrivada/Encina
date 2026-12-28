```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 20.923 ns | 8.1709 ns | 0.4479 ns |  0.56 | 0.0016 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.916 ns | 0.2877 ns | 0.0158 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 12.711 ns | 3.2638 ns | 0.1789 ns |  0.34 | 0.0007 |      56 B |        1.00 |
| CreateChangeMetadata       | 37.105 ns | 1.2729 ns | 0.0698 ns |  1.00 | 0.0007 |      56 B |        1.00 |
