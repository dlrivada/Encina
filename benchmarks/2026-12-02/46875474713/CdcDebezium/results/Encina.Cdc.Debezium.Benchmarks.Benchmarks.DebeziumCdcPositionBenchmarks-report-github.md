```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.61 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  8.028 ns |  4.243 ns | 0.2326 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 54.270 ns | 65.056 ns | 3.5659 ns |  6.76 |    0.42 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 43.813 ns | 49.653 ns | 2.7216 ns |  5.46 |    0.32 | 0.0091 |     152 B |        6.33 |
