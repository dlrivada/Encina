```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 22.483 ns | 8.1684 ns | 0.4477 ns |  0.60 | 0.0016 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.944 ns | 0.4393 ns | 0.0241 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 12.879 ns | 2.7296 ns | 0.1496 ns |  0.35 | 0.0007 |      56 B |        1.00 |
| CreateChangeMetadata       | 37.225 ns | 2.8937 ns | 0.1586 ns |  1.00 | 0.0007 |      56 B |        1.00 |
