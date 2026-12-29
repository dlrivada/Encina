```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 22.862 ns | 5.7405 ns | 0.3147 ns |  0.61 | 0.0016 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.939 ns | 0.3316 ns | 0.0182 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 13.290 ns | 5.5032 ns | 0.3016 ns |  0.36 | 0.0007 |      56 B |        1.00 |
| CreateChangeMetadata       | 37.285 ns | 2.0271 ns | 0.1111 ns |  1.00 | 0.0007 |      56 B |        1.00 |
