```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.4 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 23.461 ns | 3.5615 ns | 0.1952 ns |  0.63 | 0.0016 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.945 ns | 0.2401 ns | 0.0132 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 12.831 ns | 0.6291 ns | 0.0345 ns |  0.34 | 0.0007 |      56 B |        1.00 |
| CreateChangeMetadata       | 37.255 ns | 2.1481 ns | 0.1177 ns |  1.00 | 0.0007 |      56 B |        1.00 |
