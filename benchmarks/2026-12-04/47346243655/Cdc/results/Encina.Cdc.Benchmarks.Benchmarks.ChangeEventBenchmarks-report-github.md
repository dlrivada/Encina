```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.76GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.97 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 21.624 ns | 8.2395 ns | 0.4516 ns |  0.73 | 0.0054 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.296 ns | 0.2586 ns | 0.0142 ns |  0.11 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 13.043 ns | 5.4075 ns | 0.2964 ns |  0.44 | 0.0022 |      56 B |        1.00 |
| CreateChangeMetadata       | 29.578 ns | 2.3756 ns | 0.1302 ns |  1.00 | 0.0022 |      56 B |        1.00 |
