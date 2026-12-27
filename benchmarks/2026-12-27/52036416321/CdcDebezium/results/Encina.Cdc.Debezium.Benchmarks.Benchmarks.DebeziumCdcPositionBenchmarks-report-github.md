```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.41 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  8.022 ns | 0.0200 ns | 0.0300 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes      | 63.470 ns | 0.3452 ns | 0.5060 ns |  7.91 |    0.07 | 0.0036 |     304 B |       12.67 |
| ToBytes        | 46.734 ns | 0.2233 ns | 0.3342 ns |  5.83 |    0.05 | 0.0018 |     152 B |        6.33 |
